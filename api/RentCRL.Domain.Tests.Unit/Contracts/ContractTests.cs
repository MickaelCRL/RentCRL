using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.Contracts
{
    [TestFixture]
    public class ContractTests
    {
        private static readonly Guid OwnerId = Guid.NewGuid();
        private static readonly Guid PropertyId = Guid.NewGuid();
        private static readonly DateOnly StartDate = new(2026, 1, 15);

        private static Rent CreateRent(int month) => new(Guid.NewGuid(), new RentPeriod(2026, month), 800m, 50m, 200m, RentChangeReason.Initial);

        #region Constructor

        [Test]
        public void Constructor_ValidArgument_CreateContract()
        {
            var id = Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            var endDate = StartDate.AddYears(1);
            var (january, march) = (CreateRent(1), CreateRent(3));

            var contract = new Contract(id, OwnerId, PropertyId, tenantId, "tenant@example.com", [march, january], 800m, StartDate, endDate, "note");

            contract.Id.ShouldBe(id);
            contract.OwnerId.ShouldBe(OwnerId);
            contract.PropertyId.ShouldBe(PropertyId);
            contract.TenantId.ShouldBe(tenantId);
            contract.TenantEmail.ShouldBe("tenant@example.com");
            contract.Rents.ShouldBe([january, march]);
            contract.Deposit.ShouldBe(800m);
            contract.StartDate.ShouldBe(StartDate);
            contract.EndDate.ShouldBe(endDate);
            contract.Note.ShouldBe("note");
            contract.EntityType.ShouldBe(nameof(Contract));
        }

        [Test]
        public void Constructor_EmptyOwnerId_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), Guid.Empty, PropertyId, null, "tenant@example.com", [CreateRent(1)], 0m, StartDate, null, null));
        }

        [Test]
        public void Constructor_EmptyPropertyId_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, Guid.Empty, null, "tenant@example.com", [CreateRent(1)], 0m, StartDate, null, null));
        }

        [Test]
        public void Constructor_OwnerIsTenant_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, OwnerId, "tenant@example.com", [CreateRent(1)], 0m, StartDate, null, null));
        }

        [Test]
        public void Constructor_NullOrEmptyTenantEmail_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, null, string.Empty, [CreateRent(1)], 0m, StartDate, null, null));
        }

        [Test]
        public void Constructor_NegativeDeposit_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, null, "tenant@example.com", [CreateRent(1)], -100m, StartDate, null, null));
        }

        [Test]
        public void Constructor_DefaultStartDate_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, null, "tenant@example.com", [CreateRent(1)], 0m, default, null, null));
        }

        [Test]
        public void Constructor_EndDateBeforeStartDate_ThrowArgumentException()
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, null, "tenant@example.com", [CreateRent(1)], 0m, StartDate, StartDate.AddDays(-1), null));
        }

        // No rent, no rent for the first month, then two rents for the same month
        [TestCase()]
        [TestCase(2)]
        [TestCase(1, 3, 3)]
        public void Constructor_InvalidRents_ThrowArgumentException(params int[] months)
        {
            ShouldThrow(() => new Contract(Guid.NewGuid(), OwnerId, PropertyId, null, "tenant@example.com", months.Select(CreateRent).ToList(), 0m, StartDate, null, null));
        }

        private static void ShouldThrow(Action action) => action.ShouldThrow<ArgumentException>();

        #endregion
    }
}
