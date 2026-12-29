using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Domain.PaymentAccounts
{
    // The account belongs to the owner: rents never go through RentCRL
    public interface IPaymentAccountProvider
    {
        Task<Result<string>> CreateAccountAsync(Owner owner);
        Task<Result<string>> CreateOnboardingLinkAsync(string paymentAccountId, string returnUrl);
        Task<Result<PaymentAccountStatus>> GetStatusAsync(string paymentAccountId);

        // Calling it again for the same reference returns the same IBAN
        Task<Result<VirtualIban>> CreateVirtualIbanAsync(string paymentAccountId, Guid referenceId, string label);
        Task<Result<ReceivedTransfer>> GetTransferAsync(string paymentAccountId, string customerId, string transactionId);

        // Moves a received transfer to the owner's balance, which is then paid out to their bank account
        Task<Result> CollectTransferAsync(string paymentAccountId, ReceivedTransfer transfer);

        // Fails when the message was not signed by the provider
        Result<PaymentNotification> ReadNotification(string payload, string signature);
    }
}
