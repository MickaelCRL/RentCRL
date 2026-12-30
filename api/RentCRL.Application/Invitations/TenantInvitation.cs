namespace RentCRL.Application.Invitations
{
    public record TenantInvitation(
        Guid ContractId,
        string PropertyName,
        string OwnerFullName,
        string TenantEmail,
        decimal Rent,
        DateOnly StartDate,
        bool IsAccepted,
        bool RequiresProfile
    );
}
