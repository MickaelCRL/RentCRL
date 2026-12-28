using AutoFixture.NUnit3;
using RentCRL.Domain.RentPayments;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.RentPayments
{
    [TestFixture]
    public class RentPaymentTests
    {
        private static readonly DateTimeOffset MarchFirst = new(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset MarchLast = new(2026, 3, 31, 0, 0, 0, TimeSpan.Zero);

        [Test, AutoData]
        public void Constructor_ValidArgument_CreateRentPayment(Guid id, Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var paidAt = new DateTimeOffset(2026, 3, 3, 10, 0, 0, TimeSpan.Zero);

            var rentPayment = new RentPayment(id, contractId, ownerId, tenantId, propertyId, "2026-03", MarchFirst, MarchLast, 800m, 50m, 200m, paidAt);

            rentPayment.Period.ShouldBe("2026-03");
            rentPayment.Total.ShouldBe(850m);
            rentPayment.TenantAmount.ShouldBe(650m);
            rentPayment.PaidAt.ShouldBe(paidAt);
            rentPayment.EntityType.ShouldBe(nameof(RentPayment));
        }

        [Test, AutoData]
        public void Constructor_InvalidPeriod_ThrowArgumentException(Guid id, Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var action = () => new RentPayment(id, contractId, ownerId, tenantId, propertyId, "03/2026", MarchFirst, MarchLast, 800m, 50m, 0m, MarchFirst);

            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_HousingAidAboveTotal_ThrowArgumentException(Guid id, Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var action = () => new RentPayment(id, contractId, ownerId, tenantId, propertyId, "2026-03", MarchFirst, MarchLast, 800m, 50m, 851m, MarchFirst);

            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_OccupancyOutsidePeriod_ThrowArgumentException(Guid id, Guid contractId, Guid ownerId, Guid tenantId, Guid propertyId)
        {
            var aprilFirst = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);

            var action = () => new RentPayment(id, contractId, ownerId, tenantId, propertyId, "2026-03", MarchFirst, aprilFirst, 800m, 50m, 0m, MarchFirst);

            action.ShouldThrow<ArgumentException>();
        }
    }
}
