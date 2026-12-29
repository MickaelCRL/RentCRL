using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Users;

namespace RentCRL.Tests.Utils
{
    public class OwnerBuilder : UserBuilderGeneric<OwnerBuilder>
    {
        private Address _address = new Address("123 rue par défaut", null, "75000", "Paris", "France");
        private string _companyName;
        private string _siren;
        private string _tradeRegisterCity;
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
            _companyName = companyName;
            _siren = siren;
            _tradeRegisterCity = tradeRegisterCity;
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

        public override Owner Create()
        {
            return new Owner(_id, _auth0Id, _firstName, _lastName, _email, _phoneNumber, _address, null, null, _companyName, _siren, _paymentAccountId, _familyAllowanceFundIban, _tradeRegisterCity);
        }
    }
}
