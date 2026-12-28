using RentCRL.Domain.Base;

namespace RentCRL.Domain.Users
{
    public interface ITenantRepository : IEntityRepository<Tenant>
    {
        Task<Tenant> GetByEmailAsync(string email);
        Task<List<Tenant>> GetByIdsAsync(List<Guid> ids);
        Task<Tenant> UpdateTenantAsync(Guid tenantId, string firstName, string lastName, string phoneNumber);
    }
}
