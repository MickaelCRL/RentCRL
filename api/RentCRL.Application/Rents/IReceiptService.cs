using RentCRL.Domain.Results;

namespace RentCRL.Application.Rents
{
    public interface IReceiptService
    {
        Task<Result<ReceiptFile>> GetOwnerReceiptAsync(Guid ownerId, Guid rentPaymentId);
        Task<Result<ReceiptFile>> GetTenantReceiptAsync(Guid tenantId, Guid rentPaymentId);
        Task<Result> SendReceiptAsync(Guid ownerId, Guid rentPaymentId);
    }
}
