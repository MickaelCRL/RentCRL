namespace RentCRL.Presentation.Invitations
{
    // Profile fields are only required when the tenant account does not exist yet
    public record AcceptInvitationModel
    (
        string FirstName,
        string LastName,
        string PhoneNumber,
        bool HasAcceptedTerms = false
    )
    { }
}
