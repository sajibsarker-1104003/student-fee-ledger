using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Application.Commands;

// ======================= TAKE PAYMENT =======================
public record TakePaymentCommand(Guid StudentId, Guid BranchId, long Amount, DateTime? ReceivedAt)
    : IRequest<PaymentResult>;

public sealed class TakePaymentHandler : IRequestHandler<TakePaymentCommand, PaymentResult>
{
    private static readonly TimeSpan LockTtl = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(8);

    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IDistributedLock _lock;
    private readonly IReceiptNumberService _receipts;
    private readonly IStudentRowLocker _rowLocker;

    public TakePaymentHandler(IAppDbContext db, IClock clock, IDistributedLock distributedLock,
        IReceiptNumberService receipts, IStudentRowLocker rowLocker)
    {
        _db = db; _clock = clock; _lock = distributedLock; _receipts = receipts; _rowLocker = rowLocker;
    }

    public async Task<PaymentResult> Handle(TakePaymentCommand cmd, CancellationToken ct)
    {
        if (cmd.Amount <= 0)
            throw new ValidationFailedException("Payment amount must be a whole number greater than zero.");

        var now = _clock.UtcNow;
        var receivedAt = cmd.ReceivedAt ?? now;
        if (receivedAt > now)
            throw new ValidationFailedException("Received date and time cannot be in the future.");

        if (!await _db.Branches.AnyAsync(b => b.Id == cmd.BranchId, ct))
            throw new NotFoundException("Branch not found. Please select a valid branch.");
        if (!await _db.Students.AnyAsync(s => s.Id == cmd.StudentId, ct))
            throw new NotFoundException("Student not found.");

        // 1) cross-instance lock (Redis)   2) DB transaction   3) row lock (DB backstop)
        await using var distributedLock = await _lock.AcquireAsync(
            $"lock:student:{cmd.StudentId}", LockTtl, LockWait, ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _rowLocker.LockStudentRowAsync(cmd.StudentId, ct);

        var totalPayable = await _db.Students
            .Where(s => s.Id == cmd.StudentId)
            .Select(s => s.TotalPayable)
            .SingleAsync(ct);

        var totalPaid = await _db.Payments
            .Where(p => p.StudentId == cmd.StudentId && !p.IsReversed)
            .SumAsync(p => p.Amount, ct);

        // Throws 422 (overpayment) / 400 (bad amount)
        var newDue = PaymentRules.EnsureWithinDue(totalPayable, totalPaid, cmd.Amount);

        // Receipt number is taken inside the same transaction => rolls back with it => no gaps.
        var receiptNumber = await _receipts.NextAsync(cmd.BranchId, ct);

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            StudentId = cmd.StudentId,
            BranchId = cmd.BranchId,
            Amount = cmd.Amount,
            ReceiptNumber = receiptNumber,
            ReceivedAt = receivedAt,
            IsReversed = false,
            Version = 1,
            CreatedAt = now
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new PaymentResult(payment.Id, payment.ReceiptNumber, payment.Amount, payment.ReceivedAt, newDue);
    }
}

// ======================= REVERSE PAYMENT =======================
public record ReversePaymentCommand(Guid PaymentId, string? Reason) : IRequest<ReversalResult>;

public sealed class ReversePaymentHandler : IRequestHandler<ReversePaymentCommand, ReversalResult>
{
    private static readonly TimeSpan LockTtl = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(8);

    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IDistributedLock _lock;
    private readonly IStudentRowLocker _rowLocker;

    public ReversePaymentHandler(IAppDbContext db, IClock clock, IDistributedLock distributedLock, IStudentRowLocker rowLocker)
    {
        _db = db; _clock = clock; _lock = distributedLock; _rowLocker = rowLocker;
    }

    public async Task<ReversalResult> Handle(ReversePaymentCommand cmd, CancellationToken ct)
    {
        var reason = (cmd.Reason ?? "").Trim();
        if (reason.Length == 0)
            throw new ValidationFailedException("A reason is required to reverse a payment.");
        if (reason.Length > 500)
            throw new ValidationFailedException("Reason is too long (maximum 500 characters).");

        var studentId = await _db.Payments
            .AsNoTracking()
            .Where(p => p.Id == cmd.PaymentId)
            .Select(p => (Guid?)p.StudentId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Payment not found.");

        // Same lock key as TakePayment => all money operations on one student are serialized.
        await using var distributedLock = await _lock.AcquireAsync(
            $"lock:student:{studentId}", LockTtl, LockWait, ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _rowLocker.LockStudentRowAsync(studentId, ct);

        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == cmd.PaymentId, ct)
                      ?? throw new NotFoundException("Payment not found.");

        var now = _clock.UtcNow;
        var reversal = payment.Reverse(reason, now); // 409 if already reversed
        _db.PaymentReversals.Add(reversal);
        await _db.SaveChangesAsync(ct);

        var totalPayable = await _db.Students
            .Where(s => s.Id == studentId)
            .Select(s => s.TotalPayable)
            .SingleAsync(ct);
        var totalPaid = await _db.Payments
            .Where(p => p.StudentId == studentId && !p.IsReversed)
            .SumAsync(p => p.Amount, ct);

        await tx.CommitAsync(ct);

        return new ReversalResult(payment.Id, payment.ReceiptNumber, reversal.ReversedAt,
            PaymentRules.CalculateDue(totalPayable, totalPaid));
    }
}
