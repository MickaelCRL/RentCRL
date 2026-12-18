namespace RentCRL.Presentation.Users
{
    // Tenant as seen by an owner: no Auth0 identifier
    public record TenantModel
    (
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber
    )
    { }
}
