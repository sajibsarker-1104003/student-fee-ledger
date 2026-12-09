using System.Text.RegularExpressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Application.Commands;

public record EnrollStudentCommand(
    string? Name, string? Mobile, Guid BranchId, Guid ProgramId,
    List<Guid>? CourseIds, decimal DiscountPercent) : IRequest<EnrollmentResult>;

public sealed class EnrollStudentHandler : IRequestHandler<EnrollStudentCommand, EnrollmentResult>
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    public EnrollStudentHandler(IAppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<EnrollmentResult> Handle(EnrollStudentCommand cmd, CancellationToken ct)
    {
        var name = (cmd.Name ?? "").Trim();
        var mobile = Regex.Replace(cmd.Mobile ?? "", @"[\s\-]", "");

        if (name.Length == 0 || name.Length > 150)
            throw new ValidationFailedException("Student name is required (up to 150 characters).");
        if (!Regex.IsMatch(mobile, @"^\+?\d{10,15}$"))
            throw new ValidationFailedException("Enter a valid mobile number, for example 01712345678.");
        if (cmd.DiscountPercent < 0 || cmd.DiscountPercent > 100)
            throw new ValidationFailedException("Discount must be between 0 and 100 percent.");
        if (decimal.Round(cmd.DiscountPercent, 2) != cmd.DiscountPercent)
            throw new ValidationFailedException("Discount can have at most 2 decimal places.");

        var courseIds = (cmd.CourseIds ?? new List<Guid>()).Distinct().ToList();
        if (courseIds.Count == 0)
            throw new ValidationFailedException("Select at least one course.");

        if (!await _db.Branches.AnyAsync(b => b.Id == cmd.BranchId, ct))
            throw new NotFoundException("Branch not found. Please select a valid branch.");
        if (!await _db.Programs.AnyAsync(p => p.Id == cmd.ProgramId, ct))
            throw new NotFoundException("Program not found.");

        var courses = await _db.Courses
            .Where(c => c.ProgramId == cmd.ProgramId && courseIds.Contains(c.Id))
            .ToListAsync(ct);
        if (courses.Count != courseIds.Count)
            throw new ValidationFailedException("One or more selected courses do not belong to the selected program.");

        if (await _db.Students.AnyAsync(s => s.Mobile == mobile && s.ProgramId == cmd.ProgramId, ct))
            throw new ConflictException("A student with this mobile number is already enrolled in this program.");

        // Snapshot of current fees + calculation lives in the domain.
        var student = Student.Enroll(name, mobile, cmd.BranchId, cmd.ProgramId, cmd.DiscountPercent, courses, _clock.UtcNow);

        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);
        return new EnrollmentResult(student.Id, student.TotalFee, student.TotalDiscount, student.TotalPayable);
    }
}
