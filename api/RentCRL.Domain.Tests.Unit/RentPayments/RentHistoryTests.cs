using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    // 700 from the start of the lease in January, 750 from April, then 800 from July
    public class RentHistoryTests
    {
        private static readonly Guid NewRentId = Guid.NewGuid();

        private static ContractBuilder BuildContract() => ContractBuilder.Build()
            .WithRent(700m, 40m)
            .WithFamilyAllowanceFundAmount(100m)
            .WithDates(new DateOnly(2026, 1, 15), null);

        private static Contract CreateContract() => BuildContract()
            .WithRentChange(new RentPeriod(2026, 4), 750m, 50m, 100m)
            .WithRentChange(new RentPeriod(2026, 7), 800m, 50m, 200m)
            .Create();

        private static string Describe(IEnumerable<Rent> rents) => string.Join(" ", rents.Select(r => $"{r.EffectiveFrom}:{r.Amount:0}"));

        [TestCase(2, 700)]
        [TestCase(3, 700)]
        [TestCase(4, 750)]
        [TestCase(6, 750)]
        [TestCase(7, 800)]
        public void ComputeDue_RentChanged_UseRentOfTheMonth(int month, int expectedRent)
        {
            var contract = CreateContract();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, month));

            due.Rent.ShouldBe(expectedRent);
            due.RentId.ShouldBe(contract.Rents.Single(r => r.Amount == expectedRent).Id);
        }

        [Test]
        public void GetValidityStatus_ReturnStatusForTheCurrentMonth()
        {
            var contract = CreateContract();

            contract.Rents.Select(r => RentHistory.GetValidityStatus(contract, r, new RentPeriod(2026, 5)))
                .ShouldBe([RentValidityStatus.Past, RentValidityStatus.Current, RentValidityStatus.Upcoming]);
        }

        [TestCase(5, "2026-01:700 2026-04:750 2026-05:900", RentChangeReason.Revision)]
        [TestCase(9, "2026-01:700 2026-04:750 2026-07:800 2026-09:900", RentChangeReason.Revision)]
        [TestCase(7, "2026-01:700 2026-04:750 2026-07:900", RentChangeReason.Correction)]
        // Corrects an entry mistake: no month keeps the wrong amounts
        [TestCase(1, "2026-01:900", RentChangeReason.Correction)]
        public void Revise_NewAmounts_ReplaceRentsFromThisMonth(int month, string expected, RentChangeReason expectedReason)
        {
            var rents = RentHistory.Revise(CreateContract(), new RentPeriod(2026, month), NewRentId, 900m, 60m, 0m);

            Describe(rents).ShouldBe(expected);
            rents[^1].Reason.ShouldBe(expectedReason);
        }

        [Test]
        public void Revise_NewMonth_KeepOldRentsUnchanged()
        {
            var contract = CreateContract();

            var rents = RentHistory.Revise(contract, new RentPeriod(2026, 9), NewRentId, 900m, 60m, 0m);

            rents.Take(3).ShouldBe(contract.Rents);
            rents[^1].Id.ShouldBe(NewRentId);
        }

        // The recorded payments keep pointing to the rent
        [Test]
        public void Revise_SameMonth_KeepRentId()
        {
            var contract = CreateContract();

            RentHistory.Revise(contract, new RentPeriod(2026, 7), NewRentId, 900m, 60m, 0m)[^1].Id.ShouldBe(contract.Rents[^1].Id);
        }

        [Test]
        public void Revise_OnlyHousingAidChanged_ReturnHousingAidChange()
        {
            var rents = RentHistory.Revise(CreateContract(), new RentPeriod(2026, 9), NewRentId, 800m, 50m, 0m);

            rents[^1].Reason.ShouldBe(RentChangeReason.HousingAidChange);
        }

        [Test]
        public void Revise_BackToPreviousAmounts_CancelTheChange()
        {
            Describe(RentHistory.Revise(CreateContract(), new RentPeriod(2026, 7), NewRentId, 750m, 50m, 100m)).ShouldBe("2026-01:700 2026-04:750");
        }

        [TestCase(9, "2026-01:700 2026-04:750 2026-09:800")]
        [TestCase(7, "2026-01:700 2026-04:750 2026-07:800")]
        [TestCase(5, "2026-01:700 2026-04:750 2026-05:800")]
        [TestCase(3, "2026-01:700 2026-03:800")]
        public void MoveLastChange_ReplaceItsMonth(int month, string expected)
        {
            Describe(RentHistory.MoveLastChange(CreateContract(), new RentPeriod(2026, month))).ShouldBe(expected);
        }

        [Test]
        public void MoveLastChange_NoChange_KeepInitialRent()
        {
            var contract = BuildContract().Create();

            RentHistory.MoveLastChange(contract, new RentPeriod(2026, 5)).ShouldBe(contract.Rents);
        }

        [Test]
        public void GetLastChange_ReturnFirstMonthOfLastRent()
        {
            RentHistory.GetLastChange(CreateContract()).ShouldBe(new RentPeriod(2026, 7));
            RentHistory.GetLastChange(BuildContract().Create()).ShouldBeNull();
        }
    }
}
