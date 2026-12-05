namespace RentCRL.Application.Invitations
{
    public record TenantInvitation(
        Guid ContractId,
        string PropertyName,
        string OwnerFirstName,
        string OwnerLastName,
        string TenantEmail,
        decimal Rent,
        DateTimeOffset StartDate,
        bool IsAccepted,
        bool RequiresProfile
    );
}
