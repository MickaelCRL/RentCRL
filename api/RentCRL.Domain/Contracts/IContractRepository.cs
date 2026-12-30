using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Contracts
{
    public interface IContractRepository : IEntityRepository<Contract>
    {
        Task<List<Contract>> GetContractsByOwnerIdAsync(Guid ownerId);
        Task<List<Contract>> GetContractsByTenantIdAsync(Guid tenantId);
        Task<List<Contract>> GetContractsByPropertyIdAsync(Guid propertyId);
        Task<List<Contract>> GetPendingContractsByTenantEmailAsync(string tenantEmail);
        Task<Contract> AssignTenantAsync(Guid contractId, Guid tenantId);
        Task<Contract> UpdateContractAsync(Guid contractId, string tenantEmail, List<Rent> rents, decimal deposit, DateOnly? endDate, string note);
        Task<Contract> AssignVirtualIbanAsync(Guid contractId, VirtualIban virtualIban);
        Task<Contract> AcceptElectronicReceiptAsync(Guid contractId, DateTimeOffset acceptedAt);
    }
}
