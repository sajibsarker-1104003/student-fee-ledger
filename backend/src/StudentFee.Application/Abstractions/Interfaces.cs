using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using StudentFee.Domain;

namespace StudentFee.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Branch> Branches { get; }
    DbSet<TrainingProgram> Programs { get; }
    DbSet<Course> Courses { get; }
    DbSet<Student> Students { get; }
    DbSet<StudentCourse> StudentCourses { get; }
    DbSet<Payment> Payments { get; }
    DbSet<PaymentReversal> PaymentReversals { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>Cross-instance lock (Redis). Throws LockUnavailableException if it cannot be acquired in time.</summary>
public interface IDistributedLock
{
    Task<IAsyncDisposable> AcquireAsync(string key, TimeSpan ttl, TimeSpan wait, CancellationToken ct);
}

/// <summary>Gap-free, per-branch receipt numbers. Must be called inside the payment DB transaction.</summary>
public interface IReceiptNumberService
{
    Task<string> NextAsync(Guid branchId, CancellationToken ct);
}

/// <summary>SELECT ... FOR UPDATE on the student row inside the current transaction (DB-level backstop to the Redis lock).</summary>
public interface IStudentRowLocker
{
    Task LockStudentRowAsync(Guid studentId, CancellationToken ct);
}
