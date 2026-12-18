using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public interface ITenantService
    {
        Task<Result<Tenant>> GetTenantByIdAsync(Guid tenantId);
        Task<Result<List<Tenant>>> GetTenantsByOwnerIdAsync(Guid ownerId);
    }
}
