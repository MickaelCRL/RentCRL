using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;

namespace RentCRL.Application.Contracts
{
    public interface IContractService
    {
        Task<Result<Contract>> CreateContractAsync(Guid ownerId, Guid propertyId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, DateTimeOffset startDate, DateTimeOffset? endDate, string? note);
        Task<Result<Contract>> GetContractByIdAsync(Guid contractId);
        // Changed amounts apply from the given month, or from the current one when it is null
        Task<Result<Contract>> UpdateContractAsync(Guid contractId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, RentPeriod amountsApplyFrom, DateTimeOffset? endDate, string? note);
        Task<Result> DeleteContractByIdAsync(Guid contractId);
        Task<Result<List<Contract>>> GetContractsByOwnerIdAsync(Guid ownerId);
        Task<Result<List<TenantContract>>> GetTenantContractsAsync(Guid tenantId);
        Task<Result> AcceptTermsAsync(Guid tenantId, Guid contractId);
    }
}