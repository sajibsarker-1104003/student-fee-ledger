namespace StudentFee.Application;

public record BranchDto(Guid Id, string Name, string Code);
public record CourseDto(Guid Id, string Name, long CurrentFee);
public record ProgramDto(Guid Id, string Name, List<CourseDto> Courses);

public record EnrollmentResult(Guid StudentId, long TotalFee, long TotalDiscount, long TotalPayable);
public record PaymentResult(Guid PaymentId, string ReceiptNumber, long Amount, DateTime ReceivedAt, long NewDue);
public record ReversalResult(Guid PaymentId, string ReceiptNumber, DateTime ReversedAt, long NewDue);

public record StudentListItemDto(
    Guid Id, string Name, string Mobile, string BranchName, string ProgramName,
    long TotalPayable, long TotalPaid, long Due);

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);

public record StudentCourseDto(Guid CourseId, string CourseName, long FeeAtEnrollment);
public record ReversalDto(string Reason, DateTime ReversedAt);
public record PaymentDto(
    Guid Id, string ReceiptNumber, Guid BranchId, string BranchName, long Amount,
    DateTime ReceivedAt, bool IsReversed, ReversalDto? Reversal);

public record StudentDetailsDto(
    Guid Id, string Name, string Mobile,
    Guid BranchId, string BranchName, Guid ProgramId, string ProgramName,
    decimal DiscountPercent, long TotalFee, long TotalDiscount, long TotalPayable,
    long TotalPaid, long Due, DateTime CreatedAt,
    List<StudentCourseDto> Courses, List<PaymentDto> Payments);

public record CollectionPaymentDto(string ReceiptNumber, string StudentName, long Amount, DateTime ReceivedAt);
public record CollectionReversalDto(
    string ReceiptNumber, string StudentName, long Amount, DateTime ReversedAt,
    string Reason, DateTime OriginalReceivedAt);

public record DailyCollectionDto(
    Guid BranchId, string BranchName, string Date,
    long TotalCollected, int PaymentCount,
    long TotalReversed, int ReversalCount,
    long NetCollection,
    List<CollectionPaymentDto> Payments, List<CollectionReversalDto> Reversals);
