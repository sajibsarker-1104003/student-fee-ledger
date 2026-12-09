using MediatR;
using Microsoft.AspNetCore.Mvc;
using StudentFee.Api.Contracts;
using StudentFee.Application.Commands;
using StudentFee.Application.Queries;
using StudentFee.Domain;

namespace StudentFee.Api.Controllers;

// Controllers are intentionally thin: map request -> command/query -> MediatR. No business logic here.

[ApiController]
public class BranchesController : ControllerBase
{
    private readonly IMediator _mediator;
    public BranchesController(IMediator mediator) => _mediator = mediator;

    [HttpPost("branches")]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest req, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(new CreateBranchCommand(req.Name, req.Code), ct));

    [HttpGet("branches")]
    public async Task<IActionResult> List(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAllBranchesQuery(), ct));

    [HttpGet("branches/{id:guid}/collections")]
    public async Task<IActionResult> DailyCollection(Guid id, [FromQuery] string? date, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var day))
            throw new ValidationFailedException("Date is required in YYYY-MM-DD format.");
        return Ok(await _mediator.Send(new GetDailyCollectionQuery(id, day), ct));
    }
}

[ApiController]
public class ProgramsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ProgramsController(IMediator mediator) => _mediator = mediator;

    [HttpPost("programs")]
    public async Task<IActionResult> Create([FromBody] CreateProgramRequest req, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(new CreateProgramCommand(req.Name, req.Courses), ct));

    [HttpGet("programs")]
    public async Task<IActionResult> List(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAllProgramsQuery(), ct));
}

[ApiController]
public class CoursesController : ControllerBase
{
    private readonly IMediator _mediator;
    public CoursesController(IMediator mediator) => _mediator = mediator;

    [HttpPatch("courses/{id:guid}")]
    public async Task<IActionResult> UpdateFee(Guid id, [FromBody] UpdateCourseFeeRequest req, CancellationToken ct)
        => Ok(await _mediator.Send(new UpdateCourseFeeCommand(id, req.Fee), ct));
}

[ApiController]
public class StudentsController : ControllerBase
{
    private readonly IMediator _mediator;
    public StudentsController(IMediator mediator) => _mediator = mediator;

    [HttpPost("students")]
    public async Task<IActionResult> Enroll([FromBody] EnrollStudentRequest req, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(new EnrollStudentCommand(
            req.Name, req.Mobile, req.BranchId, req.ProgramId, req.CourseIds, req.DiscountPercent), ct));

    [HttpGet("students")]
    public async Task<IActionResult> List(
        [FromQuery] string? search, [FromQuery] Guid? branchId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetStudentsQuery(search, branchId, page, pageSize), ct));

    [HttpGet("students/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetStudentDetailsQuery(id), ct));

    [HttpPost("students/{id:guid}/payments")]
    public async Task<IActionResult> TakePayment(Guid id, [FromBody] TakePaymentRequest req, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(
            new TakePaymentCommand(id, req.BranchId, req.Amount, req.ReceivedAt?.UtcDateTime), ct));
}

[ApiController]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    public PaymentsController(IMediator mediator) => _mediator = mediator;

    [HttpPost("payments/{id:guid}/reversal")]
    public async Task<IActionResult> Reverse(Guid id, [FromBody] ReversePaymentRequest req, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(new ReversePaymentCommand(id, req.Reason), ct));
}
