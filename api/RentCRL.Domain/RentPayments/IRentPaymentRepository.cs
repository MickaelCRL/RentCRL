using RentCRL.Domain.Base;

namespace RentCRL.Domain.RentPayments
{
    public interface IRentPaymentRepository : IEntityRepository<RentPayment>
    {
        // Returns null when the rent of this month is already recorded, even by a request running at the same time
        Task<RentPayment> AddIfNotExistsAsync(RentPayment rentPayment);
        Task<List<RentPayment>> GetByOwnerIdAsync(Guid ownerId);
        Task<List<RentPayment>> GetByOwnerIdAndPeriodAsync(Guid ownerId, RentPeriod period);
        Task<List<RentPayment>> GetByTenantIdAsync(Guid tenantId);
        Task<List<RentPayment>> GetByContractIdAsync(Guid contractId);
        Task<RentPayment> GetByContractIdAndPeriodAsync(Guid contractId, RentPeriod period);
        Task<RentPayment> MarkReceiptAsDeliveredAsync(Guid rentPaymentId, DateTimeOffset deliveredAt);
        Task<RentPayment> MarkReceiptAsEmailedAsync(Guid rentPaymentId, DateTimeOffset emailedAt);
    }
}
