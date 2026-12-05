using RentCRL.Application.Invitations;

namespace RentCRL.Presentation.Invitations
{
    public static class InvitationExtensions
    {
        public static InvitationModel ToModel(this TenantInvitation invitation)
        {
            return new InvitationModel(
                invitation.ContractId,
                invitation.PropertyName,
                invitation.OwnerFirstName,
                invitation.OwnerLastName,
                invitation.TenantEmail,
                invitation.Rent,
                invitation.StartDate,
                invitation.IsAccepted,
                invitation.RequiresProfile
            );
        }
    }
}
