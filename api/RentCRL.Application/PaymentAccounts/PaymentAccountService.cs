using RentCRL.Application.Rents;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.PaymentAccounts
{
    public class PaymentAccountService : IPaymentAccountService
    {
        private const string FamilyAllowanceFundLabel = "CAF";

        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IUserRepository _userRepository;
        private readonly IContractRepository _contractRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IPaymentAccountProvider _paymentAccountProvider;
        private readonly PaymentAccountSettings _paymentAccountSettings;

        public PaymentAccountService(
            IDateTimeProvider dateTimeProvider,
            IUserRepository userRepository,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            IPaymentAccountProvider paymentAccountProvider,
            PaymentAccountSettings paymentAccountSettings
        )
        {
            _dateTimeProvider = dateTimeProvider;
            _userRepository = userRepository;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _paymentAccountProvider = paymentAccountProvider;
            _paymentAccountSettings = paymentAccountSettings;
        }

        public async Task<Result<PaymentAccountOverview>> GetOverviewAsync(Guid ownerId)
        {
            var owner = await _userRepository.GetByIdAsync(ownerId);
            if (owner?.OwnerProfile == null)
                return UserErrors.CouldNotFindUserWithId;

            if (owner.OwnerProfile.PaymentAccountId == null)
                return new PaymentAccountOverview(PaymentAccountStatus.NotCreated, null, []);

            var statusResult = await _paymentAccountProvider.GetStatusAsync(owner.OwnerProfile.PaymentAccountId);
            if (!statusResult.IsSuccess)
                return statusResult.Error;

            if (statusResult.Value != PaymentAccountStatus.Active)
                return new PaymentAccountOverview(statusResult.Value, null, []);

            return await IssueMissingIbansAsync(owner);
        }

        public async Task<Result> IssueVirtualIbansAsync(Guid ownerId)
        {
            var result = await GetOverviewAsync(ownerId);
            return result.IsSuccess ? Result.Success() : Result.Failure(result.Error);
        }

        private async Task<Result<PaymentAccountOverview>> IssueMissingIbansAsync(User owner)
        {
            var familyAllowanceFundIban = owner.OwnerProfile.FamilyAllowanceFundIban;
            if (familyAllowanceFundIban == null)
            {
                var ibanResult = await _paymentAccountProvider.CreateVirtualIbanAsync(owner.OwnerProfile.PaymentAccountId, owner.Id, FamilyAllowanceFundLabel);
                if (!ibanResult.IsSuccess)
                    return ibanResult.Error;

                familyAllowanceFundIban = ibanResult.Value;
                await _userRepository.AssignFamilyAllowanceFundIbanAsync(owner.Id, familyAllowanceFundIban);
            }

            var today = FrenchCalendar.Today(_dateTimeProvider);
            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(owner.Id) ?? [];
            var properties = await _propertyRepository.GetPropertiesByOwnerIdAsync(owner.Id) ?? [];
            var contractIbans = new List<ContractIban>();

            foreach (var contract in contracts.Where(c => !c.EndDate.HasValue || c.EndDate >= today))
            {
                var propertyName = properties.FirstOrDefault(p => p.Id == contract.PropertyId)?.Name ?? string.Empty;
                var virtualIban = contract.VirtualIban;

                if (virtualIban == null)
                {
                    var ibanResult = await _paymentAccountProvider.CreateVirtualIbanAsync(
                        owner.OwnerProfile.PaymentAccountId, contract.Id, $"{propertyName} – {contract.TenantEmail}");
                    if (!ibanResult.IsSuccess)
                        return ibanResult.Error;

                    virtualIban = ibanResult.Value;
                    await _contractRepository.AssignVirtualIbanAsync(contract.Id, virtualIban);
                }

                contractIbans.Add(new ContractIban(contract.Id, propertyName, contract.TenantEmail, virtualIban));
            }

            return new PaymentAccountOverview(
                PaymentAccountStatus.Active,
                familyAllowanceFundIban,
                contractIbans.OrderBy(c => c.PropertyName).ToList()
            );
        }

        public async Task<Result<string>> StartOnboardingAsync(Guid ownerId)
        {
            var owner = await _userRepository.GetByIdAsync(ownerId);
            if (owner?.OwnerProfile == null)
                return UserErrors.CouldNotFindUserWithId;

            var paymentAccountId = owner.OwnerProfile.PaymentAccountId;
            if (paymentAccountId == null)
            {
                var accountResult = await _paymentAccountProvider.CreateAccountAsync(owner);
                if (!accountResult.IsSuccess)
                    return accountResult.Error;

                paymentAccountId = accountResult.Value;
                await _userRepository.AssignPaymentAccountAsync(ownerId, paymentAccountId);
            }

            var returnUrl = $"{_paymentAccountSettings.AppBaseUrl.TrimEnd('/')}/payment-account";
            return await _paymentAccountProvider.CreateOnboardingLinkAsync(paymentAccountId, returnUrl);
        }
    }
}
