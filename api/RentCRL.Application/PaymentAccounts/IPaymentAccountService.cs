using RentCRL.Domain.Results;

namespace RentCRL.Application.PaymentAccounts
{
    public interface IPaymentAccountService
    {
        // Also issues the missing IBANs, so opening the page repairs a missed notification
        Task<Result<PaymentAccountOverview>> GetOverviewAsync(Guid ownerId);

        // One IBAN per current lease and one for the family allowance fund. Does nothing until the account is active.
        Task<Result> IssueVirtualIbansAsync(Guid ownerId);

        // Opens the account on the first call and returns the link to the provider's form
        Task<Result<string>> StartOnboardingAsync(Guid ownerId);
    }
}
