using RentCRL.Domain;
using RentCRL.Domain.Users;
using RentCRL.Presentation.Addresses;

namespace RentCRL.Presentation.Users
{
    public static class OwnerExtensions
    {
        public static OwnerModel ToOwnerModel(this User owner)
        {
            var profile = owner.OwnerProfile;

            return new OwnerModel(
                owner.Id,
                owner.Auth0Id,
                owner.FirstName,
                owner.LastName,
                owner.Email,
                owner.PhoneNumber,
                profile.Address.ToModel(),
                profile.Company?.Name,
                profile.Company?.Siren,
                profile.PaymentAccountId != null,
                profile.IsLegalIdentityLocked,
                profile.Company?.TradeRegisterCity,
                owner.Roles.Select(r => r.ToString()).ToList()
            );
        }

        // Null when the owner rents in their own name
        public static Company ToCompany(string companyName, string siren, string tradeRegisterCity)
        {
            return string.IsNullOrWhiteSpace(companyName) ? null : new Company(companyName, siren, tradeRegisterCity);
        }
    }
}
