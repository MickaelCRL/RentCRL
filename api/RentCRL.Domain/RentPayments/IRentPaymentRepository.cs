using RentCRL.Domain.Base;

namespace RentCRL.Domain.RentPayments
{
    public interface IRentPaymentRepository : IEntityRepository<RentPayment>
    {
        Task<List<RentPayment>> GetByOwnerIdAndPeriodAsync(Guid ownerId, string period);
        Task<List<RentPayment>> GetByTenantIdAsync(Guid tenantId);
        Task<List<RentPayment>> GetByContractIdAsync(Guid contractId);
        Task<RentPayment> GetByContractIdAndPeriodAsync(Guid contractId, string period);
        Task<RentPayment> MarkReceiptAsDeliveredAsync(Guid rentPaymentId, DateTimeOffset deliveredAt);
        Task<RentPayment> MarkReceiptAsEmailedAsync(Guid rentPaymentId, DateTimeOffset emailedAt);
    }
}
