namespace StudentFee.Domain;

public class Branch
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class TrainingProgram
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<Course> Courses { get; set; } = new();
}

public class Course
{
    public Guid Id { get; set; }
    public Guid ProgramId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Whole Taka. Changing it never touches student_courses snapshots.</summary>
    public long CurrentFee { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public TrainingProgram? Program { get; set; }

    public void ChangeFee(long newFee, DateTime now)
    {
        if (newFee <= 0) throw new ValidationFailedException("Course fee must be a whole number greater than zero.");
        CurrentFee = newFee;
        UpdatedAt = now;
    }
}

public class Student
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public Guid ProgramId { get; set; }
    public decimal DiscountPercent { get; set; }
    public long TotalFee { get; set; }
    public long TotalDiscount { get; set; }
    public long TotalPayable { get; set; }
    public DateTime CreatedAt { get; set; }

    public Branch? Branch { get; set; }
    public TrainingProgram? Program { get; set; }
    public List<StudentCourse> StudentCourses { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();

    /// <summary>
    /// Creates a student and takes an immutable snapshot of every selected course fee.
    /// All money maths happens here (never in the UI).
    /// </summary>
    public static Student Enroll(
        string name, string mobile, Guid branchId, Guid programId,
        decimal discountPercent, IReadOnlyCollection<Course> courses, DateTime now)
    {
        if (courses.Count == 0)
            throw new ValidationFailedException("Select at least one course.");

        var student = new Student
        {
            Id = Guid.NewGuid(),
            Name = name,
            Mobile = mobile,
            BranchId = branchId,
            ProgramId = programId,
            DiscountPercent = discountPercent,
            CreatedAt = now
        };

        foreach (var course in courses)
        {
            student.StudentCourses.Add(new StudentCourse
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CourseId = course.Id,
                FeeAtEnrollment = course.CurrentFee,
                CreatedAt = now
            });
        }

        student.TotalFee = student.StudentCourses.Sum(c => c.FeeAtEnrollment);
        student.TotalDiscount = FeeCalculator.CalculateDiscount(student.TotalFee, discountPercent);
        student.TotalPayable = student.TotalFee - student.TotalDiscount;
        return student;
    }
}

public class StudentCourse
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public long FeeAtEnrollment { get; set; }
    public DateTime CreatedAt { get; set; }
    public Student? Student { get; set; }
    public Course? Course { get; set; }
}

public class Payment
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    /// <summary>Branch where the money was collected.</summary>
    public Guid BranchId { get; set; }
    public long Amount { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public bool IsReversed { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; }

    public Student? Student { get; set; }
    public Branch? Branch { get; set; }
    public PaymentReversal? Reversal { get; set; }

    public PaymentReversal Reverse(string reason, DateTime now)
    {
        if (IsReversed) throw new ConflictException("This payment has already been reversed.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ValidationFailedException("A reason is required to reverse a payment.");

        IsReversed = true;
        Version++;
        return new PaymentReversal
        {
            Id = Guid.NewGuid(),
            PaymentId = Id,
            Reason = reason.Trim(),
            ReversedAt = now,
            CreatedAt = now
        };
    }
}

public class PaymentReversal
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ReversedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public Payment? Payment { get; set; }
}

/// <summary>One row per branch. Incremented inside the payment transaction => gap-free receipts.</summary>
public class BranchReceiptCounter
{
    public Guid BranchId { get; set; }
    public long LastNumber { get; set; }
}
