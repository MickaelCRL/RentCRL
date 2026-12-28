using RentCRL.Domain.RentPayments;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    [TestFixture]
    public class RentPeriodTests
    {
        [Test]
        public void TryParse_ValidPeriod_ReturnPeriod()
        {
            RentPeriod.TryParse("2026-02", out var period).ShouldBeTrue();

            period.Year.ShouldBe(2026);
            period.Month.ShouldBe(2);
            period.LastDay.ShouldBe(new DateOnly(2026, 2, 28));
            period.ToString().ShouldBe("2026-02");
        }

        [TestCase("")]
        [TestCase("2026-13")]
        [TestCase("2026-2")]
        [TestCase("02-2026")]
        [TestCase(null)]
        public void TryParse_InvalidPeriod_ReturnFalse(string? value)
        {
            RentPeriod.TryParse(value, out _).ShouldBeFalse();
        }
    }
}
