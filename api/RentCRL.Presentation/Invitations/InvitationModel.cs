namespace RentCRL.Presentation.Invitations
{
    public record InvitationModel
    (
        Guid ContractId,
        string PropertyName,
        string OwnerFirstName,
        string OwnerLastName,
        string TenantEmail,
        decimal Rent,
        DateTimeOffset StartDate,
        bool IsAccepted,
        bool RequiresProfile
    )
    { }
}
