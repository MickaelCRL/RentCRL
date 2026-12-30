using AutoFixture;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Tests.Utils
{
    public class ContractBuilder
    {
        private readonly Fixture _fixture = new();
        private Guid _id;
        private Guid _ownerId;
        private Guid _propertyId;
        private Guid? _tenantId;
        private string _tenantEmail;
        private decimal _rent;
        private decimal _charges;
        private decimal _deposit;
        private decimal _familyAllowanceFundAmount;
        private DateOnly _startDate;
        private DateOnly? _endDate;
        private string _note;
        private VirtualIban _virtualIban;
        private DateTimeOffset? _electronicReceiptAcceptedAt;
        private DateTimeOffset _created = DateTimeOffset.UtcNow;
        private readonly List<Rent> _rentChanges = [];

        public ContractBuilder()
        {
            _id = _fixture.Create<Guid>();
            _ownerId = _fixture.Create<Guid>();
            _propertyId = _fixture.Create<Guid>();
            _tenantId = _fixture.Create<Guid?>();
            _tenantEmail = _fixture.Create<string>() + "@example.com";
            _rent = Math.Abs(_fixture.Create<decimal>()) + 1;
            _charges = Math.Abs(_fixture.Create<decimal>());
            _deposit = Math.Abs(_fixture.Create<decimal>());
            _familyAllowanceFundAmount = Math.Abs(_fixture.Create<decimal>());
            _startDate = DateOnly.FromDateTime(DateTime.UtcNow);
            _endDate = _startDate.AddYears(1);
            _note = _fixture.Create<string>();
        }

        public static ContractBuilder Build() => new();

        public ContractBuilder WithId(Guid id)
        {
            _id = id;
            return this;
        }

        public ContractBuilder WithOwnerId(Guid ownerId)
        {
            _ownerId = ownerId;
            return this;
        }

        public ContractBuilder WithPropertyId(Guid propertyId)
        {
            _propertyId = propertyId;
            return this;
        }

        public ContractBuilder WithTenantId(Guid? tenantId)
        {
            _tenantId = tenantId;
            return this;
        }

        public ContractBuilder WithRent(decimal rent, decimal charges)
        {
            _rent = rent;
            _charges = charges;
            return this;
        }

        public ContractBuilder WithFamilyAllowanceFundAmount(decimal familyAllowanceFundAmount)
        {
            _familyAllowanceFundAmount = familyAllowanceFundAmount;
            return this;
        }

        public ContractBuilder WithDates(DateOnly startDate, DateOnly? endDate)
        {
            _startDate = startDate;
            _endDate = endDate;
            return this;
        }

        public ContractBuilder WithTenantEmail(string tenantEmail)
        {
            _tenantEmail = tenantEmail;
            return this;
        }

        public ContractBuilder WithVirtualIban(string customerId, DateTimeOffset createdAt)
        {
            _virtualIban = new VirtualIban(customerId, "FR7630001007941234567890185", "TESTFRPP", "SCI Les Lilas", createdAt);
            return this;
        }

        public ContractBuilder WithElectronicReceiptAcceptedAt(DateTimeOffset? acceptedAt)
        {
            _electronicReceiptAcceptedAt = acceptedAt;
            return this;
        }

        public ContractBuilder WithCreated(DateTimeOffset created)
        {
            _created = created;
            return this;
        }

        public ContractBuilder WithRentChange(RentPeriod effectiveFrom, decimal rent, decimal charges, decimal familyAllowanceFundAmount)
        {
            _rentChanges.Add(new Rent(Guid.NewGuid(), effectiveFrom, rent, charges, familyAllowanceFundAmount, RentChangeReason.Revision));
            return this;
        }

        public Contract Create()
        {
            var initialRent = new Rent(Guid.NewGuid(), RentPeriod.From(_startDate), _rent, _charges, _familyAllowanceFundAmount, RentChangeReason.Initial);

            return new Contract(
                _id,
                _ownerId,
                _propertyId,
                _tenantId,
                _tenantEmail,
                [initialRent, .. _rentChanges],
                _deposit,
                _startDate,
                _endDate,
                _note,
                _created,
                null,
                _virtualIban,
                _electronicReceiptAcceptedAt
            );
        }
    }
}