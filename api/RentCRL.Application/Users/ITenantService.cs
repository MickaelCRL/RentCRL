using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public interface ITenantService
    {
        Task<Result<User>> GetTenantByIdAsync(Guid tenantId);
        Task<Result<List<User>>> GetTenantsByOwnerIdAsync(Guid ownerId);
        Task<Result<User>> UpdateTenantAsync(Guid tenantId, string firstName, string lastName, string phoneNumber);
    }
}
