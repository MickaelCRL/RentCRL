using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    // 700 until March, 750 until June, then 800
    public class RentHistoryTests
    {
        private static readonly PreviousRent UntilMarch = new("2026-03", 700m, 40m, 100m);
        private static readonly PreviousRent UntilJune = new("2026-06", 750m, 50m, 100m);

        private static Contract CreateContract(params PreviousRent[] previousRents) => ContractBuilder.Build()
            .WithRent(800m, 50m)
            .WithFamilyAllowanceFundAmount(200m)
            .WithDates(new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero), null)
            .WithPreviousRents(previousRents)
            .Create();

        [TestCase(2, 700)]
        [TestCase(3, 700)]
        [TestCase(4, 750)]
        [TestCase(6, 750)]
        [TestCase(7, 800)]
        public void ComputeDue_RentChanged_UseAmountsOfTheMonth(int month, int expectedRent)
        {
            var due = RentCalculator.ComputeDue(CreateContract(UntilMarch, UntilJune), new RentPeriod(2026, month));

            due.Rent.ShouldBe(expectedRent);
        }

        [Test]
        public void Revise_FirstChange_KeepAmountsUntilThePreviousMonth()
        {
            RentHistory.Revise(CreateContract(), new RentPeriod(2026, 5)).ShouldBe([new PreviousRent("2026-04", 800m, 50m, 200m)]);
        }

        [Test]
        public void Revise_BeforeAnotherChange_ReplaceIt()
        {
            RentHistory.Revise(CreateContract(UntilMarch, UntilJune), new RentPeriod(2026, 5))
                .ShouldBe([UntilMarch, UntilJune with { UntilPeriod = "2026-04" }]);
        }

        [Test]
        public void Revise_SameMonthAsLastChange_KeepHistory()
        {
            RentHistory.Revise(CreateContract(UntilMarch, UntilJune), new RentPeriod(2026, 7)).ShouldBe([UntilMarch, UntilJune]);
        }

        // Corrects an entry mistake: no month keeps the wrong amounts
        [Test]
        public void Revise_FromTheStartOfTheLease_ClearHistory()
        {
            RentHistory.Revise(CreateContract(UntilMarch), new RentPeriod(2026, 1)).ShouldBeEmpty();
        }

        [TestCase(9, "2026-03,2026-08")]
        [TestCase(7, "2026-03,2026-06")]
        [TestCase(5, "2026-03,2026-04")]
        public void MoveLastChange_ReplaceItsMonth(int month, string expectedUntilPeriods)
        {
            var result = RentHistory.MoveLastChange(CreateContract(UntilMarch, UntilJune), new RentPeriod(2026, month));

            string.Join(",", result.Select(p => p.UntilPeriod)).ShouldBe(expectedUntilPeriods);
            result.Select(p => p.Rent).ShouldBe([700m, 750m]);
        }

        [Test]
        public void MoveLastChange_NoChange_KeepEmptyHistory()
        {
            RentHistory.MoveLastChange(CreateContract(), new RentPeriod(2026, 5)).ShouldBeEmpty();
        }

        [Test]
        public void GetLastChange_ReturnFirstMonthOfCurrentAmounts()
        {
            RentHistory.GetLastChange(CreateContract(UntilMarch, UntilJune)).ShouldBe(new RentPeriod(2026, 7));
            RentHistory.GetLastChange(CreateContract()).ShouldBeNull();
        }
    }
}
