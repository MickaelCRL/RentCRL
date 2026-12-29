using RentCRL.Domain.Results;

namespace RentCRL.Application.BankTransfers
{
    public interface IBankTransferService
    {
        // Can be called several times with the same message: the provider retries until it succeeds
        Task<Result> HandleNotificationAsync(string payload, string signature);
        Task<Result<List<OwnerBankTransfer>>> GetOwnerTransfersAsync(Guid ownerId);
        Task<Result> MarkAsReviewedAsync(Guid ownerId, Guid bankTransferId);
    }
}
