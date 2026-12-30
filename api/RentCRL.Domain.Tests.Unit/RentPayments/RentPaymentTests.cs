using AutoFixture.NUnit3;
using RentCRL.Domain.RentPayments;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    [TestFixture]
    public class RentPaymentTests
    {
        private static readonly DateTimeOffset PaidAt = new(2026, 3, 3, 10, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly MarchFirst = new(2026, 3, 1);
        private static readonly DateOnly MarchLast = new(2026, 3, 31);

        [Test, AutoData]
        public void Constructor_ValidArgument_CreateRentPayment(Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var rentPayment = new RentPayment(contractId, ownerId, tenantId, propertyId, Guid.NewGuid(), new RentPeriod(2026, 3), MarchFirst, MarchLast, 800m, 50m, 200m, PaidAt);

            rentPayment.Period.ShouldBe(new RentPeriod(2026, 3));
            rentPayment.Total.ShouldBe(850m);
            rentPayment.TenantAmount.ShouldBe(650m);
            rentPayment.PaidAt.ShouldBe(PaidAt);
            rentPayment.EntityType.ShouldBe(nameof(RentPayment));
        }

        [Test, AutoData]
        public void Constructor_PeriodIsNull_ThrowArgumentException(Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var action = () => new RentPayment(contractId, ownerId, tenantId, propertyId, Guid.NewGuid(), null, MarchFirst, MarchLast, 800m, 50m, 0m, PaidAt);

            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_HousingAidAboveTotal_ThrowArgumentException(Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var action = () => new RentPayment(contractId, ownerId, tenantId, propertyId, Guid.NewGuid(), new RentPeriod(2026, 3), MarchFirst, MarchLast, 800m, 50m, 851m, PaidAt);

            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_OccupancyOutsidePeriod_ThrowArgumentException(Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var aprilFirst = new DateOnly(2026, 4, 1);

            var action = () => new RentPayment(contractId, ownerId, tenantId, propertyId, Guid.NewGuid(), new RentPeriod(2026, 3), MarchFirst, aprilFirst, 800m, 50m, 0m, PaidAt);

            action.ShouldThrow<ArgumentException>();
        }
    }
}
