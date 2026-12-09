using System.Text.RegularExpressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Application.Commands;

// ---------- Create branch ----------
public record CreateBranchCommand(string? Name, string? Code) : IRequest<BranchDto>;

public sealed class CreateBranchHandler : IRequestHandler<CreateBranchCommand, BranchDto>
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    public CreateBranchHandler(IAppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<BranchDto> Handle(CreateBranchCommand cmd, CancellationToken ct)
    {
        var name = (cmd.Name ?? "").Trim();
        var code = (cmd.Code ?? "").Trim().ToUpperInvariant();

        if (name.Length == 0 || name.Length > 100)
            throw new ValidationFailedException("Branch name is required (up to 100 characters).");
        if (!Regex.IsMatch(code, "^[A-Z0-9]{2,10}$"))
            throw new ValidationFailedException("Branch code must be 2 to 10 letters or digits, for example DHK.");
        if (await _db.Branches.AnyAsync(b => b.Code == code, ct))
            throw new ConflictException($"A branch with code {code} already exists.");

        var branch = new Branch { Id = Guid.NewGuid(), Name = name, Code = code, CreatedAt = _clock.UtcNow };
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync(ct);
        return new BranchDto(branch.Id, branch.Name, branch.Code);
    }
}

// ---------- Create program (+ courses) ----------
public record CourseInput(string? Name, long Fee);
public record CreateProgramCommand(string? Name, List<CourseInput>? Courses) : IRequest<ProgramDto>;

public sealed class CreateProgramHandler : IRequestHandler<CreateProgramCommand, ProgramDto>
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    public CreateProgramHandler(IAppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<ProgramDto> Handle(CreateProgramCommand cmd, CancellationToken ct)
    {
        var name = (cmd.Name ?? "").Trim();
        if (name.Length == 0 || name.Length > 150)
            throw new ValidationFailedException("Program name is required (up to 150 characters).");

        var inputs = cmd.Courses ?? new List<CourseInput>();
        if (inputs.Count == 0)
            throw new ValidationFailedException("Add at least one course to the program.");

        var now = _clock.UtcNow;
        var program = new TrainingProgram { Id = Guid.NewGuid(), Name = name, CreatedAt = now };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var input in inputs)
        {
            var courseName = (input.Name ?? "").Trim();
            if (courseName.Length == 0 || courseName.Length > 150)
                throw new ValidationFailedException("Every course needs a name (up to 150 characters).");
            if (input.Fee <= 0)
                throw new ValidationFailedException($"Fee for \"{courseName}\" must be a whole number greater than zero.");
            if (!seen.Add(courseName))
                throw new ValidationFailedException($"Course \"{courseName}\" is listed twice.");

            program.Courses.Add(new Course
            {
                Id = Guid.NewGuid(), ProgramId = program.Id, Name = courseName,
                CurrentFee = input.Fee, CreatedAt = now, UpdatedAt = now
            });
        }

        _db.Programs.Add(program);
        await _db.SaveChangesAsync(ct);
        return new ProgramDto(program.Id, program.Name,
            program.Courses.Select(c => new CourseDto(c.Id, c.Name, c.CurrentFee)).ToList());
    }
}

// ---------- Update course fee ----------
public record UpdateCourseFeeCommand(Guid CourseId, long Fee) : IRequest<CourseDto>;

public sealed class UpdateCourseFeeHandler : IRequestHandler<UpdateCourseFeeCommand, CourseDto>
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    public UpdateCourseFeeHandler(IAppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<CourseDto> Handle(UpdateCourseFeeCommand cmd, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == cmd.CourseId, ct)
                     ?? throw new NotFoundException("Course not found.");

        // Only current_fee changes. student_courses.fee_at_enrollment is never touched.
        course.ChangeFee(cmd.Fee, _clock.UtcNow);
        await _db.SaveChangesAsync(ct);
        return new CourseDto(course.Id, course.Name, course.CurrentFee);
    }
}
