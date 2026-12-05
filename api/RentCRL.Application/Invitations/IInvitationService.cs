using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Invitations
{
    public interface IInvitationService
    {
        Task<Result> SendTenantInvitationAsync(Guid ownerId, Guid contractId);
        Task<Result<TenantInvitation>> GetTenantInvitationAsync(Guid contractId, string email);
        Task<Result<Tenant>> AcceptTenantInvitationAsync(Guid contractId, string auth0Id, string email, string firstName, string lastName, string phoneNumber);
    }
}
