using RentCRL.Domain.Base;

namespace RentCRL.Domain.Contracts
{
    public interface IContractRepository : IEntityRepository<Contract>
    {
        Task<List<Contract>> GetContractsByOwnerIdAsync(Guid ownerId);
        Task<Contract> AssignTenantAsync(Guid contractId, Guid tenantId);
    }
}
