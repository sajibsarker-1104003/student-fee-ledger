using MediatR;
using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;

namespace StudentFee.Application.Queries;

public record GetAllBranchesQuery : IRequest<List<BranchDto>>;

public sealed class GetAllBranchesHandler : IRequestHandler<GetAllBranchesQuery, List<BranchDto>>
{
    private readonly IAppDbContext _db;
    public GetAllBranchesHandler(IAppDbContext db) => _db = db;

    public Task<List<BranchDto>> Handle(GetAllBranchesQuery q, CancellationToken ct) =>
        _db.Branches.AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BranchDto(b.Id, b.Name, b.Code))
            .ToListAsync(ct);
}

public record GetAllProgramsQuery : IRequest<List<ProgramDto>>;

public sealed class GetAllProgramsHandler : IRequestHandler<GetAllProgramsQuery, List<ProgramDto>>
{
    private readonly IAppDbContext _db;
    public GetAllProgramsHandler(IAppDbContext db) => _db = db;

    public async Task<List<ProgramDto>> Handle(GetAllProgramsQuery q, CancellationToken ct)
    {
        var programs = await _db.Programs.AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.Name,
                Courses = p.Courses.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name, c.CurrentFee }).ToList()
            })
            .ToListAsync(ct);

        return programs
            .Select(p => new ProgramDto(p.Id, p.Name,
                p.Courses.Select(c => new CourseDto(c.Id, c.Name, c.CurrentFee)).ToList()))
            .ToList();
    }
}
