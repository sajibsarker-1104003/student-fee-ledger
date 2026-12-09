using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Application.Queries;

// ---------------- Student list ----------------
public record GetStudentsQuery(string? Search, Guid? BranchId, int Page, int PageSize) : IRequest<PagedResult<StudentListItemDto>>;

public sealed class GetStudentsHandler : IRequestHandler<GetStudentsQuery, PagedResult<StudentListItemDto>>
{
    private readonly IAppDbContext _db;
    public GetStudentsHandler(IAppDbContext db) => _db = db;

    public async Task<PagedResult<StudentListItemDto>> Handle(GetStudentsQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);

        var query = _db.Students.AsNoTracking().AsQueryable();

        if (q.BranchId.HasValue)
            query = query.Where(s => s.BranchId == q.BranchId.Value);

        var term = (q.Search ?? "").Trim().ToLower();
        if (term.Length > 0)
            query = query.Where(s => s.Name.ToLower().Contains(term) || s.Mobile.Contains(term));

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Mobile,
                BranchName = s.Branch!.Name,
                ProgramName = s.Program!.Name,
                s.TotalPayable,
                Paid = s.Payments.Where(p => !p.IsReversed).Sum(p => (long?)p.Amount) ?? 0
            })
            .ToListAsync(ct);

        var items = rows
            .Select(r => new StudentListItemDto(r.Id, r.Name, r.Mobile, r.BranchName, r.ProgramName,
                r.TotalPayable, r.Paid, PaymentRules.CalculateDue(r.TotalPayable, r.Paid)))
            .ToList();

        return new PagedResult<StudentListItemDto>(items, total, page, pageSize);
    }
}

// ---------------- Student details / ledger ----------------
public record GetStudentDetailsQuery(Guid StudentId) : IRequest<StudentDetailsDto>;

public sealed class GetStudentDetailsHandler : IRequestHandler<GetStudentDetailsQuery, StudentDetailsDto>
{
    private readonly IAppDbContext _db;
    public GetStudentDetailsHandler(IAppDbContext db) => _db = db;

    public async Task<StudentDetailsDto> Handle(GetStudentDetailsQuery q, CancellationToken ct)
    {
        var s = await _db.Students.AsNoTracking()
            .Where(x => x.Id == q.StudentId)
            .Select(x => new
            {
                x.Id, x.Name, x.Mobile, x.BranchId, BranchName = x.Branch!.Name,
                x.ProgramId, ProgramName = x.Program!.Name,
                x.DiscountPercent, x.TotalFee, x.TotalDiscount, x.TotalPayable, x.CreatedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Student not found.");

        var courses = await _db.StudentCourses.AsNoTracking()
            .Where(c => c.StudentId == q.StudentId)
            .OrderBy(c => c.Course!.Name)
            .Select(c => new StudentCourseDto(c.CourseId, c.Course!.Name, c.FeeAtEnrollment))
            .ToListAsync(ct);

        var paymentRows = await _db.Payments.AsNoTracking()
            .Where(p => p.StudentId == q.StudentId)
            .OrderByDescending(p => p.ReceivedAt)
            .ThenByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id, p.ReceiptNumber, p.BranchId, BranchName = p.Branch!.Name,
                p.Amount, p.ReceivedAt, p.IsReversed,
                Reason = p.Reversal != null ? p.Reversal.Reason : null,
                ReversedAt = p.Reversal != null ? (DateTime?)p.Reversal.ReversedAt : null
            })
            .ToListAsync(ct);

        var payments = paymentRows
            .Select(p => new PaymentDto(p.Id, p.ReceiptNumber, p.BranchId, p.BranchName, p.Amount,
                p.ReceivedAt, p.IsReversed,
                p.ReversedAt.HasValue ? new ReversalDto(p.Reason ?? "", p.ReversedAt.Value) : null))
            .ToList();

        var totalPaid = payments.Where(p => !p.IsReversed).Sum(p => p.Amount);

        return new StudentDetailsDto(s.Id, s.Name, s.Mobile, s.BranchId, s.BranchName, s.ProgramId, s.ProgramName,
            s.DiscountPercent, s.TotalFee, s.TotalDiscount, s.TotalPayable,
            totalPaid, PaymentRules.CalculateDue(s.TotalPayable, totalPaid), s.CreatedAt, courses, payments);
    }
}
