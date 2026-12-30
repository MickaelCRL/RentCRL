using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Users;

namespace RentCRL.Tests.Utils
{
    public class OwnerBuilder : UserBuilderGeneric<OwnerBuilder>
    {
        private Address _address = new Address("123 rue par défaut", null, "75000", "Paris", "France");
        private Company _company;
        private readonly List<Role> _roles = [Role.Owner];
        private string _paymentAccountId;
        private VirtualIban _familyAllowanceFundIban;

        protected override OwnerBuilder GetBuilder() => this;

        public static OwnerBuilder Build()
        {
            return new OwnerBuilder();
        }

        public OwnerBuilder WithAddress(Address address)
        {
            _address = address;
            return this;
        }

        public OwnerBuilder WithCompany(string companyName, string siren, string tradeRegisterCity = "Lyon")
        {
            _company = new Company(companyName, siren, tradeRegisterCity);
            return this;
        }

        public OwnerBuilder WithPaymentAccountId(string paymentAccountId)
        {
            _paymentAccountId = paymentAccountId;
            return this;
        }

        public OwnerBuilder WithFamilyAllowanceFundIban(string customerId, DateTimeOffset createdAt)
        {
            _familyAllowanceFundIban = new VirtualIban(customerId, "FR7630001007941234567890186", "TESTFRPP", "SCI Les Lilas", createdAt);
            return this;
        }

        public OwnerBuilder WithTenantRole()
        {
            _roles.Add(Role.Tenant);
            return this;
        }

        public override User Create()
        {
            var ownerProfile = new OwnerProfile(_address, _company, _paymentAccountId, _familyAllowanceFundIban);
            return new User(_id, _auth0Id, _firstName, _lastName, _email, _phoneNumber, _roles, ownerProfile);
        }
    }
}
