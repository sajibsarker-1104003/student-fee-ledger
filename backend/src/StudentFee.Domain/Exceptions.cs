namespace StudentFee.Domain;

public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

/// <summary>HTTP 400</summary>
public sealed class ValidationFailedException : DomainException
{
    public ValidationFailedException(string message) : base(message) { }
}

/// <summary>HTTP 404</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>HTTP 409</summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>HTTP 422 – payment is larger than the outstanding due.</summary>
public sealed class OverpaymentException : DomainException
{
    public long Due { get; }
    public long Attempted { get; }

    public OverpaymentException(long due, long attempted)
        : base($"Payment of ৳{attempted:N0} is more than the outstanding due of ৳{due:N0}.")
    {
        Due = due;
        Attempted = attempted;
    }
}

/// <summary>HTTP 503 – could not get the per-student lock in time.</summary>
public sealed class LockUnavailableException : DomainException
{
    public LockUnavailableException(string message) : base(message) { }
}
