using StudentFee.Application.Commands;

namespace StudentFee.Api.Contracts;

public record ErrorResponse(string Code, string Message);

public record CreateBranchRequest(string? Name, string? Code);
public record CreateProgramRequest(string? Name, List<CourseInput>? Courses);
public record UpdateCourseFeeRequest(long Fee);
public record EnrollStudentRequest(
    string? Name, string? Mobile, Guid BranchId, Guid ProgramId,
    List<Guid>? CourseIds, decimal DiscountPercent);
public record TakePaymentRequest(Guid BranchId, long Amount, DateTimeOffset? ReceivedAt);
public record ReversePaymentRequest(string? Reason);
