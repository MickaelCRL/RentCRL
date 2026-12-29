namespace RentCRL.Presentation.Invitations
{
    /// <summary>
    /// Profile fields are only required when the tenant account does not exist yet.
    /// </summary>
    public record AcceptInvitationModel
    (
        string FirstName,
        string LastName,
        string PhoneNumber,
        bool HasAcceptedTerms = false
    )
    { }
}
