namespace RentCRL.Presentation.Invitations
{
    public record InvitationModel
    (
        Guid ContractId,
        string PropertyName,
        string OwnerFullName,
        string TenantEmail,
        decimal Rent,
        DateOnly StartDate,
        bool IsAccepted,
        bool RequiresProfile
    )
    { }
}
