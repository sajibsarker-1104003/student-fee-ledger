using FluentAssertions;
using StudentFee.Domain;
using Xunit;

namespace StudentFee.Tests;

public class FeeCalculatorTests
{
    [Theory]
    [InlineData(175, 50, 88)]        // 87.5  -> 88  (AwayFromZero)
    [InlineData(1, 50, 1)]           // 0.5   -> 1
    [InlineData(12345, 10, 1235)]    // 1234.5 -> 1235
    [InlineData(10000, 33.33, 3333)]
    [InlineData(100, 33.33, 33)]     // 33.33 -> 33
    [InlineData(5000, 0, 0)]
    [InlineData(5000, 100, 5000)]
    public void Discount_is_rounded_away_from_zero(long fee, double percent, long expected)
        => FeeCalculator.CalculateDiscount(fee, (decimal)percent).Should().Be(expected);

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Discount_outside_0_to_100_is_rejected(double percent)
        => FluentActions.Invoking(() => FeeCalculator.CalculateDiscount(1000, (decimal)percent))
            .Should().Throw<ValidationFailedException>();
}

public class PaymentRulesTests
{
    [Fact]
    public void Partial_payment_returns_remaining_due()
        => PaymentRules.EnsureWithinDue(1000, 300, 200).Should().Be(500);

    [Fact]
    public void Full_payment_brings_due_to_zero()
        => PaymentRules.EnsureWithinDue(1000, 300, 700).Should().Be(0);

    [Fact]
    public void Overpayment_is_rejected()
        => FluentActions.Invoking(() => PaymentRules.EnsureWithinDue(1000, 300, 701))
            .Should().Throw<OverpaymentException>();

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Non_positive_amount_is_rejected(long amount)
        => FluentActions.Invoking(() => PaymentRules.EnsureWithinDue(1000, 0, amount))
            .Should().Throw<ValidationFailedException>();
}

public class ReceiptNumberTests
{
    [Fact]
    public void Receipt_is_ten_digits_zero_padded()
    {
        ReceiptNumber.Format(42).Should().Be("0000000042");
        ReceiptNumber.Format(42).Should().HaveLength(10);
    }
}

public class DhakaTimeTests
{
    [Fact]
    public void Dhaka_day_maps_to_previous_evening_utc()
    {
        var (start, end) = DhakaTime.DayRangeUtc(new DateOnly(2026, 12, 9));
        start.Should().Be(new DateTime(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc));
        end.Should().Be(new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Payment_just_after_midnight_dhaka_belongs_to_next_dhaka_day()
    {
        // 18:30 UTC on 8 Dec == 00:30 on 9 Dec in Dhaka
        var utc = new DateTime(2026, 12, 8, 18, 30, 0, DateTimeKind.Utc);
        DhakaTime.ToDhakaDate(utc).Should().Be(new DateOnly(2026, 12, 9));
    }
}

public class ReversalTests
{
    [Fact]
    public void Payment_can_only_be_reversed_once()
    {
        var p = new Payment { Id = Guid.NewGuid(), Amount = 500, ReceiptNumber = "0000000001" };
        var r = p.Reverse("Wrong student", DateTime.UtcNow);

        r.PaymentId.Should().Be(p.Id);
        p.IsReversed.Should().BeTrue();
        FluentActions.Invoking(() => p.Reverse("again", DateTime.UtcNow)).Should().Throw<ConflictException>();
    }

    [Fact]
    public void Reason_is_mandatory()
    {
        var p = new Payment { Id = Guid.NewGuid(), Amount = 500 };
        FluentActions.Invoking(() => p.Reverse("  ", DateTime.UtcNow)).Should().Throw<ValidationFailedException>();
    }
}

public class EnrollmentTests
{
    [Fact]
    public void Enrollment_snapshots_fees_and_later_fee_change_does_not_affect_payable()
    {
        var c1 = new Course { Id = Guid.NewGuid(), Name = "Frontend", CurrentFee = 5000 };
        var c2 = new Course { Id = Guid.NewGuid(), Name = "Backend", CurrentFee = 7500 };

        var s = Student.Enroll("Rahim", "01712345678", Guid.NewGuid(), Guid.NewGuid(), 10, new[] { c1, c2 }, DateTime.UtcNow);

        s.TotalFee.Should().Be(12500);
        s.TotalDiscount.Should().Be(1250);
        s.TotalPayable.Should().Be(11250);

        c1.ChangeFee(9000, DateTime.UtcNow);

        s.TotalPayable.Should().Be(11250);
        s.StudentCourses.Single(x => x.CourseId == c1.Id).FeeAtEnrollment.Should().Be(5000);
    }
}
