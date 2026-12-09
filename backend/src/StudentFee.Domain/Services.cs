namespace StudentFee.Domain;

public static class FeeCalculator
{
    /// <summary>discount = Round(totalFee × percent / 100, AwayFromZero), whole Taka.</summary>
    public static long CalculateDiscount(long totalFee, decimal discountPercent)
    {
        if (totalFee < 0) throw new ValidationFailedException("Total fee cannot be negative.");
        if (discountPercent < 0 || discountPercent > 100)
            throw new ValidationFailedException("Discount must be between 0 and 100 percent.");

        var raw = totalFee * discountPercent / 100m;
        return (long)Math.Round(raw, 0, MidpointRounding.AwayFromZero);
    }
}

public static class PaymentRules
{
    public static long CalculateDue(long totalPayable, long totalPaidNonReversed)
        => totalPayable - totalPaidNonReversed;

    /// <summary>Throws if the amount is invalid or bigger than the due. Returns the due after this payment.</summary>
    public static long EnsureWithinDue(long totalPayable, long totalPaidNonReversed, long amount)
    {
        if (amount <= 0)
            throw new ValidationFailedException("Payment amount must be a whole number greater than zero.");

        var due = CalculateDue(totalPayable, totalPaidNonReversed);
        if (amount > due) throw new OverpaymentException(due, amount);
        return due - amount;
    }
}

public static class ReceiptNumber
{
    public const long Max = 9_999_999_999;

    /// <summary>10-digit, zero padded, e.g. 0000000042</summary>
    public static string Format(long sequence)
    {
        if (sequence < 1 || sequence > Max)
            throw new InvalidOperationException("Receipt sequence is out of range.");
        return sequence.ToString("D10");
    }
}

/// <summary>Business day = Asia/Dhaka (UTC+6, no DST), independent of server timezone.</summary>
public static class DhakaTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(6);

    public static (DateTime StartUtc, DateTime EndUtc) DayRangeUtc(DateOnly date)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), Offset);
        return (start.UtcDateTime, start.AddDays(1).UtcDateTime);
    }

    public static DateOnly ToDhakaDate(DateTime utc)
    {
        var u = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return DateOnly.FromDateTime(new DateTimeOffset(u).ToOffset(Offset).DateTime);
    }
}
