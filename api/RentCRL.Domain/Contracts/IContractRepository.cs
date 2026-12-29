using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Contracts
{
    public interface IContractRepository : IEntityRepository<Contract>
    {
        Task<List<Contract>> GetContractsByOwnerIdAsync(Guid ownerId);
        Task<List<Contract>> GetContractsByTenantIdAsync(Guid tenantId);
        Task<List<Contract>> GetContractsByPropertyIdAsync(Guid propertyId);
        Task<Contract> AssignTenantAsync(Guid contractId, Guid tenantId);
        Task<Contract> UpdateContractAsync(Guid contractId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, List<PreviousRent> previousRents, DateTimeOffset? endDate, string note);
        Task<Contract> AssignVirtualIbanAsync(Guid contractId, VirtualIban virtualIban);
        Task<Contract> AcceptElectronicReceiptAsync(Guid contractId, DateTimeOffset acceptedAt);
    }
}
