using RentCRL.Presentation.Addresses;

namespace RentCRL.Presentation.Users
{
    // The email is not editable: it links the profile to the Auth0 account
    public record UpdateOwnerModel
    (
        string FirstName,
        string LastName,
        string PhoneNumber,
        AddressModel Address,
        string CompanyName = null,
        string Siren = null,
        string TradeRegisterCity = null
    )
    { }
}
