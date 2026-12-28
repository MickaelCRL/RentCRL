using RentCRL.Domain.RentPayments;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    [TestFixture]
    public class RentCalculatorTests
    {
        private static DateTimeOffset Date(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

        [Test]
        public void ComputeDue_FullMonth_ReturnContractAmounts()
        {
            var contract = ContractBuilder.Build()
                .WithRent(800m, 50m)
                .WithFamilyAllowanceFundAmount(200m)
                .WithDates(Date(2026, 1, 1), null)
                .Create();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, 3));

            due.Rent.ShouldBe(800m);
            due.Charges.ShouldBe(50m);
            due.FamilyAllowanceFundAmount.ShouldBe(200m);
            due.Total.ShouldBe(850m);
            due.TenantAmount.ShouldBe(650m);
            due.OccupancyStart.ShouldBe(new DateOnly(2026, 3, 1));
            due.OccupancyEnd.ShouldBe(new DateOnly(2026, 3, 31));
        }

        [Test]
        public void ComputeDue_MoveInDuringMonth_ProrateRentAndNoHousingAid()
        {
            var contract = ContractBuilder.Build()
                .WithRent(1000m, 62m)
                .WithFamilyAllowanceFundAmount(200m)
                .WithDates(Date(2026, 3, 16), null)
                .Create();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, 3));

            // 16 days occupied out of 31
            due.Rent.ShouldBe(516.13m);
            due.Charges.ShouldBe(32m);
            due.FamilyAllowanceFundAmount.ShouldBe(0m);
            due.OccupancyStart.ShouldBe(new DateOnly(2026, 3, 16));
            due.OccupancyEnd.ShouldBe(new DateOnly(2026, 3, 31));
        }

        [Test]
        public void ComputeDue_MoveInOnFirstDay_FullRentAndNoHousingAid()
        {
            var contract = ContractBuilder.Build()
                .WithRent(800m, 50m)
                .WithFamilyAllowanceFundAmount(200m)
                .WithDates(Date(2026, 3, 1), null)
                .Create();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, 3));

            due.Rent.ShouldBe(800m);
            due.FamilyAllowanceFundAmount.ShouldBe(0m);
        }

        [Test]
        public void ComputeDue_MoveOutDuringMonth_ProrateRent()
        {
            var contract = ContractBuilder.Build()
                .WithRent(900m, 0m)
                .WithFamilyAllowanceFundAmount(100m)
                .WithDates(Date(2025, 1, 1), Date(2026, 4, 10))
                .Create();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, 4));

            // 10 days occupied out of 30
            due.Rent.ShouldBe(300m);
            due.FamilyAllowanceFundAmount.ShouldBe(100m);
            due.OccupancyEnd.ShouldBe(new DateOnly(2026, 4, 10));
        }

        [Test]
        public void ComputeDue_HousingAidAboveProratedRent_CapHousingAid()
        {
            var contract = ContractBuilder.Build()
                .WithRent(900m, 0m)
                .WithFamilyAllowanceFundAmount(400m)
                .WithDates(Date(2025, 1, 1), Date(2026, 4, 3))
                .Create();

            var due = RentCalculator.ComputeDue(contract, new RentPeriod(2026, 4));

            due.Rent.ShouldBe(90m);
            due.FamilyAllowanceFundAmount.ShouldBe(90m);
            due.TenantAmount.ShouldBe(0m);
        }

        [Test]
        public void IsActiveDuring_ContractEndedBeforePeriod_ReturnFalse()
        {
            var contract = ContractBuilder.Build()
                .WithDates(Date(2025, 1, 1), Date(2026, 2, 28))
                .Create();

            RentCalculator.IsActiveDuring(contract, new RentPeriod(2026, 3)).ShouldBeFalse();
        }

        [Test]
        public void IsActiveDuring_ContractStartsAfterPeriod_ReturnFalse()
        {
            var contract = ContractBuilder.Build()
                .WithDates(Date(2026, 4, 1), null)
                .Create();

            RentCalculator.IsActiveDuring(contract, new RentPeriod(2026, 3)).ShouldBeFalse();
        }

        [TestCase(2026, 3, 5, RentStatus.Pending)]
        [TestCase(2026, 3, 6, RentStatus.Late)]
        [TestCase(2026, 2, 20, RentStatus.Pending)]
        public void GetStatus_NotPaid_DependsOnDueDay(int year, int month, int day, RentStatus expected)
        {
            var status = RentCalculator.GetStatus(new RentPeriod(2026, 3), isPaid: false, new DateOnly(year, month, day));

            status.ShouldBe(expected);
        }

        [Test]
        public void GetStatus_Paid_ReturnPaid()
        {
            var status = RentCalculator.GetStatus(new RentPeriod(2026, 3), isPaid: true, new DateOnly(2026, 6, 1));

            status.ShouldBe(RentStatus.Paid);
        }
    }
}
