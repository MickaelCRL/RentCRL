using Newtonsoft.Json;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Users
{
    public class Owner : User
    {
        public Address Address { get; private set; }

        // Only for owners renting through a company (SCI, SARL...)
        public string CompanyName { get; private set; }
        public string Siren { get; private set; }
        // City of the trade register (RCS) the company is registered in, as written on its Kbis
        public string TradeRegisterCity { get; private set; }

        // Account opened by the owner at the payment provider to receive the rents
        public string PaymentAccountId { get; private set; }

        // The family allowance fund (CAF) knows one bank account per landlord, whatever the number of tenants
        public VirtualIban FamilyAllowanceFundIban { get; private set; }

        // The payment account and the IBANs given to the tenants carry this identity
        [JsonIgnore]
        public bool IsLegalIdentityLocked => FamilyAllowanceFundIban != null;

        // Legal landlord: the company when there is one, otherwise the person
        [JsonIgnore]
        public string FullName => CompanyName ?? $"{FirstName} {LastName}";

        public Owner(Guid id, string auth0Id, string firstName, string lastName, string email, string phoneNumber, Address address, string companyName = null, string siren = null, string tradeRegisterCity = null)
            : base(id, auth0Id, firstName, lastName, email, phoneNumber, nameof(Owner))
        {
            InitializeProperties(address, companyName, siren, tradeRegisterCity);
        }

        [JsonConstructor]
        public Owner
        (
            Guid id,
            string auth0Id,
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            Address address,
            DateTimeOffset? created,
            DateTimeOffset? modified,
            string companyName = null,
            string siren = null,
            string paymentAccountId = null,
            VirtualIban familyAllowanceFundIban = null,
            string tradeRegisterCity = null
        )
          : base(id, auth0Id, firstName, lastName, email, phoneNumber, nameof(Owner), created, modified)
        {
            InitializeProperties(address, companyName, siren, tradeRegisterCity);
            PaymentAccountId = paymentAccountId;
            FamilyAllowanceFundIban = familyAllowanceFundIban;
        }

        private void InitializeProperties(Address address, string companyName, string siren, string tradeRegisterCity)
        {
            Address = address ?? throw new ArgumentNullException(nameof(address));

            if (string.IsNullOrWhiteSpace(companyName) != string.IsNullOrWhiteSpace(siren))
                throw new ArgumentException("CompanyName and Siren must be provided together.", nameof(companyName));

            if (string.IsNullOrWhiteSpace(companyName))
                return;

            if (!Regexes.Siren.IsMatch(siren))
                throw new ArgumentException("Siren is not valid.", nameof(siren));

            CompanyName = companyName;
            Siren = siren;
            TradeRegisterCity = tradeRegisterCity;
        }
    }
}
