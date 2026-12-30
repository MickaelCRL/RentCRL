using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using Serilog;
using Stripe;
using System.Security.Cryptography;
using System.Text;

namespace RentCRL.Infrastructure.PaymentAccounts
{
    public class StripePaymentAccountProvider : IPaymentAccountProvider
    {
        // Merchant category code: real estate agents and managers, rentals
        private const string RentalMerchantCategoryCode = "6513";
        private const string Currency = "eur";
        private const string Country = "FR";

        private readonly StripeSettings _stripeSettings;
        private readonly ILogger _logger;

        public StripePaymentAccountProvider(StripeSettings stripeSettings, ILogger logger)
        {
            _stripeSettings = stripeSettings;
            _logger = logger;
        }

        public Task<Result<string>> CreateAccountAsync(User owner)
        {
            var company = owner.OwnerProfile.Company;
            var isCompany = company != null;
            var options = new AccountCreateOptions
            {
                Country = Country,
                Email = owner.Email,
                BusinessType = isCompany ? "company" : "individual",
                Company = isCompany ? new AccountCompanyOptions { Name = company.Name, TaxId = company.Siren } : null,
                Individual = isCompany ? null : new AccountIndividualOptions { FirstName = owner.FirstName, LastName = owner.LastName, Email = owner.Email },
                BusinessProfile = new AccountBusinessProfileOptions
                {
                    Mcc = RentalMerchantCategoryCode,
                    ProductDescription = "Location de logements : encaissement des loyers par virement"
                },
                // Stripe collects its fees from the owner's account and bears the losses, not RentCRL
                Controller = new AccountControllerOptions
                {
                    Fees = new AccountControllerFeesOptions { Payer = "account" },
                    Losses = new AccountControllerLossesOptions { Payments = "stripe" },
                    RequirementCollection = "stripe",
                    StripeDashboard = new AccountControllerStripeDashboardOptions { Type = "full" }
                },
                // Stripe requires card payments and transfers on this type of account, RentCRL only uses bank transfers
                Capabilities = new AccountCapabilitiesOptions
                {
                    CardPayments = new AccountCapabilitiesCardPaymentsOptions { Requested = true },
                    Transfers = new AccountCapabilitiesTransfersOptions { Requested = true },
                    SepaBankTransferPayments = new AccountCapabilitiesSepaBankTransferPaymentsOptions { Requested = true }
                },
                Metadata = new Dictionary<string, string> { ["ownerId"] = owner.Id.ToString() }
            };

            // A double click must not open two accounts, but a corrected identity needs a new one
            var identity = $"{company?.Name}|{company?.Siren}|{owner.FirstName}|{owner.LastName}|{owner.Email}";
            var identityHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
            var requestOptions = new RequestOptions { IdempotencyKey = $"owner-account-{owner.Id}-{identityHash}" };

            return ExecuteAsync(async client =>
            {
                var account = await new AccountService(client).CreateAsync(options, requestOptions);
                return account.Id;
            });
        }

        public Task<Result<string>> CreateOnboardingLinkAsync(string paymentAccountId, string returnUrl)
        {
            var options = new AccountLinkCreateOptions
            {
                Account = paymentAccountId,
                ReturnUrl = returnUrl,
                // Links are single use: an expired one brings the owner back to the page to get a new one
                RefreshUrl = returnUrl,
                Type = "account_onboarding"
            };

            return ExecuteAsync(async client =>
            {
                var link = await new AccountLinkService(client).CreateAsync(options);
                return link.Url;
            });
        }

        public Task<Result<PaymentAccountStatus>> GetStatusAsync(string paymentAccountId)
        {
            return ExecuteAsync(async client =>
            {
                var account = await new AccountService(client).GetAsync(paymentAccountId);
                return ToStatus(account);
            });
        }

        public Task<Result<VirtualIban>> CreateVirtualIbanAsync(string paymentAccountId, Guid referenceId, string label)
        {
            return ExecuteAsync(async client =>
            {
                await EnableBankTransfersAsync(client, paymentAccountId);

                var customer = await new CustomerService(client).CreateAsync(
                    new CustomerCreateOptions
                    {
                        Name = label,
                        Metadata = new Dictionary<string, string> { ["referenceId"] = referenceId.ToString() }
                    },
                    new RequestOptions { StripeAccount = paymentAccountId, IdempotencyKey = $"virtual-iban-{referenceId}" }
                );

                var instructions = await new CustomerFundingInstructionsService(client).CreateAsync(
                    customer.Id,
                    new CustomerFundingInstructionsCreateOptions
                    {
                        FundingType = "bank_transfer",
                        Currency = Currency,
                        BankTransfer = new CustomerFundingInstructionsBankTransferOptions
                        {
                            Type = "eu_bank_transfer",
                            EuBankTransfer = new CustomerFundingInstructionsBankTransferEuBankTransferOptions { Country = Country }
                        }
                    },
                    new RequestOptions { StripeAccount = paymentAccountId }
                );

                var iban = instructions.BankTransfer.FinancialAddresses.First(a => a.Iban != null).Iban;
                return new VirtualIban(customer.Id, iban.Iban, iban.Bic, iban.AccountHolderName, ToUtc(customer.Created));
            });
        }

        public Task<Result<ReceivedTransfer>> GetTransferAsync(string paymentAccountId, string customerId, string transactionId)
        {
            return ExecuteAsync(async client =>
            {
                var transaction = await new CustomerCashBalanceTransactionService(client).GetAsync(
                    customerId, transactionId, null, new RequestOptions { StripeAccount = paymentAccountId });
                var bankTransfer = transaction.Funded?.BankTransfer;

                return new ReceivedTransfer(
                    transaction.Id,
                    customerId,
                    transaction.NetAmount / 100m,
                    bankTransfer?.Reference,
                    bankTransfer?.EuBankTransfer?.SenderName,
                    bankTransfer?.EuBankTransfer?.IbanLast4,
                    ToUtc(transaction.Created)
                );
            });
        }

        public async Task<Result> CollectTransferAsync(string paymentAccountId, ReceivedTransfer transfer)
        {
            var amount = (long)(transfer.Amount * 100);

            var result = await ExecuteAsync(async client =>
            {
                var cashBalance = await new CustomerCashBalanceService(client).GetAsync(
                    transfer.CustomerId, null, new RequestOptions { StripeAccount = paymentAccountId });

                // Already collected by a previous notification
                if (cashBalance.Available == null || !cashBalance.Available.TryGetValue(Currency, out var available) || available < amount)
                    return true;

                await new PaymentIntentService(client).CreateAsync(
                    new PaymentIntentCreateOptions
                    {
                        Amount = amount,
                        Currency = Currency,
                        Customer = transfer.CustomerId,
                        Description = transfer.Reference,
                        Confirm = true,
                        AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true, AllowRedirects = "never" },
                        PaymentMethodData = new PaymentIntentPaymentMethodDataOptions { Type = "customer_balance" },
                        PaymentMethodOptions = new PaymentIntentPaymentMethodOptionsOptions
                        {
                            CustomerBalance = new PaymentIntentPaymentMethodOptionsCustomerBalanceOptions
                            {
                                FundingType = "bank_transfer",
                                BankTransfer = new PaymentIntentPaymentMethodOptionsCustomerBalanceBankTransferOptions
                                {
                                    Type = "eu_bank_transfer",
                                    EuBankTransfer = new PaymentIntentPaymentMethodOptionsCustomerBalanceBankTransferEuBankTransferOptions { Country = Country }
                                }
                            }
                        }
                    },
                    new RequestOptions { StripeAccount = paymentAccountId, IdempotencyKey = $"collect-{transfer.TransactionId}" }
                );

                return true;
            });

            return result.IsSuccess ? Result.Success() : Result.Failure(result.Error);
        }

        public Result<PaymentNotification> ReadNotification(string payload, string signature)
        {
            if (string.IsNullOrWhiteSpace(_stripeSettings.WebhookSecret))
            {
                _logger.Error("Stripe WebhookSecret is not configured.");
                return PaymentAccountErrors.InvalidNotification;
            }

            // Not signed, so not sent by Stripe. Checked here because ConstructEvent does not support a missing signature
            if (string.IsNullOrWhiteSpace(signature))
                return PaymentAccountErrors.InvalidNotification;

            try
            {
                // Throws when the message is not signed with our secret, was modified or is too old
                // Only identifiers are read from the message, so its API version does not matter
                var stripeEvent = EventUtility.ConstructEvent(payload, signature, _stripeSettings.WebhookSecret, throwOnApiVersionMismatch: false);

                if (stripeEvent.Type == EventTypes.AccountUpdated)
                    return new PaymentNotification(PaymentNotificationType.AccountUpdated, stripeEvent.Account);

                if (stripeEvent.Type == EventTypes.CustomerCashBalanceTransactionCreated
                    && stripeEvent.Data.Object is CustomerCashBalanceTransaction { Type: "funded", Currency: Currency } transaction)
                    return new PaymentNotification(PaymentNotificationType.TransferReceived, stripeEvent.Account, transaction.CustomerId, transaction.Id);

                return new PaymentNotification(PaymentNotificationType.Other, stripeEvent.Account);
            }
            catch (StripeException ex)
            {
                _logger.Warning(ex, "Stripe notification rejected");
                return PaymentAccountErrors.InvalidNotification;
            }
        }

        // Bank transfers are off by default on a new account, which would prevent collecting the money received
        private static async Task EnableBankTransfersAsync(IStripeClient client, string paymentAccountId)
        {
            var requestOptions = new RequestOptions { StripeAccount = paymentAccountId };
            var service = new PaymentMethodConfigurationService(client);
            var configurations = await service.ListAsync(null, requestOptions);

            foreach (var configuration in configurations.Where(c => c.CustomerBalance?.Available != true))
            {
                await service.UpdateAsync(
                    configuration.Id,
                    new PaymentMethodConfigurationUpdateOptions
                    {
                        CustomerBalance = new PaymentMethodConfigurationCustomerBalanceOptions
                        {
                            DisplayPreference = new PaymentMethodConfigurationCustomerBalanceDisplayPreferenceOptions { Preference = "on" }
                        }
                    },
                    requestOptions
                );
            }
        }

        private static DateTimeOffset ToUtc(DateTime date) => new(DateTime.SpecifyKind(date, DateTimeKind.Utc));

        private static PaymentAccountStatus ToStatus(Account account)
        {
            if (account.PayoutsEnabled && account.Capabilities?.SepaBankTransferPayments == "active")
                return PaymentAccountStatus.Active;

            var isWaitingForOwner = !account.DetailsSubmitted || account.Requirements?.CurrentlyDue?.Count > 0;
            return isWaitingForOwner ? PaymentAccountStatus.Incomplete : PaymentAccountStatus.InReview;
        }

        private async Task<Result<T>> ExecuteAsync<T>(Func<IStripeClient, Task<T>> action)
        {
            if (string.IsNullOrWhiteSpace(_stripeSettings.SecretKey))
            {
                _logger.Error("Stripe SecretKey is not configured.");
                return PaymentAccountErrors.PaymentProviderUnavailable;
            }

            try
            {
                return await action(new StripeClient(_stripeSettings.SecretKey));
            }
            catch (StripeException ex)
            {
                _logger.Error(ex, "Stripe request failed with code {Code}", ex.StripeError?.Code);
            }
            catch (HttpRequestException ex)
            {
                _logger.Error(ex, "Stripe could not be reached");
            }

            return PaymentAccountErrors.PaymentProviderUnavailable;
        }
    }
}
