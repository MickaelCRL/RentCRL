namespace RentCRL.Presentation.Users
{
    // The email and the Auth0 identifier come from the access token
    public record CreateUserModel
    (
        string FirstName,
        string LastName,
        string PhoneNumber
    )
    { }
}
