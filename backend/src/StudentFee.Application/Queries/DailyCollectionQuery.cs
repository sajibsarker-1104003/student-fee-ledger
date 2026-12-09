using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Application.Queries;

public record GetDailyCollectionQuery(Guid BranchId, DateOnly Date) : IRequest<DailyCollectionDto>;

public sealed class GetDailyCollectionHandler : IRequestHandler<GetDailyCollectionQuery, DailyCollectionDto>
{
    private readonly IAppDbContext _db;
    public GetDailyCollectionHandler(IAppDbContext db) => _db = db;

    public async Task<DailyCollectionDto> Handle(GetDailyCollectionQuery q, CancellationToken ct)
    {
        var branch = await _db.Branches.AsNoTracking()
            .Where(b => b.Id == q.BranchId)
            .Select(b => new { b.Id, b.Name })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Branch not found.");

        // Asia/Dhaka calendar day -> UTC [start, end)
        var (start, end) = DhakaTime.DayRangeUtc(q.Date);

        // Payments count on their receivedAt day. Later reversals do NOT remove them from that day,
        // so a past day's report is immutable.
        var payments = await _db.Payments.AsNoTracking()
            .Where(p => p.BranchId == q.BranchId && p.ReceivedAt >= start && p.ReceivedAt < end)
            .OrderBy(p => p.ReceivedAt)
            .Select(p => new CollectionPaymentDto(p.ReceiptNumber, p.Student!.Name, p.Amount, p.ReceivedAt))
            .ToListAsync(ct);

        // Reversals count on the day they were performed (original payment's branch).
        var reversals = await _db.PaymentReversals.AsNoTracking()
            .Where(r => r.Payment!.BranchId == q.BranchId && r.ReversedAt >= start && r.ReversedAt < end)
            .OrderBy(r => r.ReversedAt)
            .Select(r => new CollectionReversalDto(
                r.Payment!.ReceiptNumber, r.Payment.Student!.Name, r.Payment.Amount,
                r.ReversedAt, r.Reason, r.Payment.ReceivedAt))
            .ToListAsync(ct);

        var collected = payments.Sum(p => p.Amount);
        var reversed = reversals.Sum(r => r.Amount);

        return new DailyCollectionDto(branch.Id, branch.Name, q.Date.ToString("yyyy-MM-dd"),
            collected, payments.Count, reversed, reversals.Count, collected - reversed, payments, reversals);
    }
}
