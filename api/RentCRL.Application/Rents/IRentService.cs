using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;

namespace RentCRL.Application.Rents
{
    public interface IRentService
    {
        Task<Result<List<RentLine>>> GetOwnerRentsAsync(Guid ownerId, RentPeriod period);
        // Every month still to pay, up to the next one, since the lease is managed here
        Task<Result<List<RentLine>>> GetOwnerUnpaidRentsAsync(Guid ownerId);
        Task<Result<RentPayment>> RecordRentPaymentAsync(Guid ownerId, Guid contractId, RentPeriod period, DateTimeOffset paidAt, decimal? familyAllowanceFundAmount);
        Task<Result> DeleteRentPaymentAsync(Guid ownerId, Guid rentPaymentId);
        Task<Result<List<TenantRentPayment>>> GetTenantRentPaymentsAsync(Guid tenantId);
    }
}
