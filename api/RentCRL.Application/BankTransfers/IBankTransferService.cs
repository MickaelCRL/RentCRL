using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Results;

namespace RentCRL.Application.BankTransfers
{
    public interface IBankTransferService
    {
        // Can be called several times with the same message: the provider retries until it succeeds
        Task<Result> HandleNotificationAsync(string payload, string signature);
        Task<Result<List<OwnerBankTransfer>>> GetOwnerTransfersAsync(Guid ownerId);
        // The owner chooses the rents paid by a transfer that could not be matched
        Task<Result> AllocateTransferAsync(Guid ownerId, Guid bankTransferId, List<SelectedRent> selectedRents);
        // For a transfer that pays no rent, or a rent already recorded by hand
        Task<Result> MarkAsReviewedAsync(Guid ownerId, Guid bankTransferId);
    }
}
