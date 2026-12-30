using Newtonsoft.Json;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Users
{
    // What RentCRL needs to know about a user who rents out properties
    public record OwnerProfile
    {
        public Address Address { get; }

        // Null when the owner rents in their own name
        public Company Company { get; }

        // Account opened by the owner at the payment provider to receive the rents
        public string PaymentAccountId { get; }

        // The family allowance fund (CAF) knows one bank account per landlord, whatever the number of tenants
        public VirtualIban FamilyAllowanceFundIban { get; }

        // The payment account and the IBANs given to the tenants carry this identity
        [JsonIgnore]
        public bool IsLegalIdentityLocked => FamilyAllowanceFundIban != null;

        public OwnerProfile(Address address, Company company = null, string paymentAccountId = null, VirtualIban familyAllowanceFundIban = null)
        {
            Address = address ?? throw new ArgumentNullException(nameof(address));
            Company = company;
            PaymentAccountId = paymentAccountId;
            FamilyAllowanceFundIban = familyAllowanceFundIban;
        }
    }
}
