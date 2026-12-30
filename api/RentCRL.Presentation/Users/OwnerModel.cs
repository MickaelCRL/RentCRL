using RentCRL.Presentation.Addresses;

namespace RentCRL.Presentation.Users
{
    public record OwnerModel : UserModel
    {
        public AddressModel Address { get; init; }
        public string CompanyName { get; init; }
        public string Siren { get; init; }
        public string TradeRegisterCity { get; init; }
        // Read only, like Id, Auth0Id and Email: ignored when creating an owner
        public bool HasPaymentAccount { get; init; }
        public bool IsLegalIdentityLocked { get; init; }

        public OwnerModel(
            Guid Id,
            string Auth0Id,
            string FirstName,
            string LastName,
            string Email,
            string PhoneNumber,
            AddressModel Address,
            string CompanyName = null,
            string Siren = null,
            bool HasPaymentAccount = false,
            bool IsLegalIdentityLocked = false,
            string TradeRegisterCity = null,
            List<string> Roles = null
        )
        : base(Id, Auth0Id, FirstName, LastName, Email, PhoneNumber, Roles)
        {
            this.Address = Address;
            this.CompanyName = CompanyName;
            this.Siren = Siren;
            this.TradeRegisterCity = TradeRegisterCity;
            this.HasPaymentAccount = HasPaymentAccount;
            this.IsLegalIdentityLocked = IsLegalIdentityLocked;
        }
    }
}
