using RentCRL.Application.PaymentAccounts;
using RentCRL.Application.Rents;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.BankTransfers
{
    public class BankTransferService : IBankTransferService
    {
        private readonly IPaymentAccountProvider _paymentAccountProvider;
        private readonly IPaymentAccountService _paymentAccountService;
        private readonly IRentService _rentService;
        private readonly IReceiptService _receiptService;
        private readonly IBankTransferRepository _bankTransferRepository;
        private readonly IOwnerRepository _ownerRepository;
        private readonly IContractRepository _contractRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly IRentPaymentRepository _rentPaymentRepository;

        public BankTransferService(
            IPaymentAccountProvider paymentAccountProvider,
            IPaymentAccountService paymentAccountService,
            IRentService rentService,
            IReceiptService receiptService,
            IBankTransferRepository bankTransferRepository,
            IOwnerRepository ownerRepository,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            ITenantRepository tenantRepository,
            IRentPaymentRepository rentPaymentRepository
        )
        {
            _paymentAccountProvider = paymentAccountProvider;
            _paymentAccountService = paymentAccountService;
            _rentService = rentService;
            _receiptService = receiptService;
            _bankTransferRepository = bankTransferRepository;
            _ownerRepository = ownerRepository;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _tenantRepository = tenantRepository;
            _rentPaymentRepository = rentPaymentRepository;
        }

        public async Task<Result> HandleNotificationAsync(string payload, string signature)
        {
            var notificationResult = _paymentAccountProvider.ReadNotification(payload, signature);
            if (!notificationResult.IsSuccess)
                return Result.Failure(notificationResult.Error);

            var notification = notificationResult.Value;
            if (notification.Type == PaymentNotificationType.Other || string.IsNullOrEmpty(notification.PaymentAccountId))
                return Result.Success();

            var owner = await _ownerRepository.GetByPaymentAccountIdAsync(notification.PaymentAccountId);
            // Account unknown to this environment: retrying would not help
            if (owner == null)
                return Result.Success();

            return notification.Type == PaymentNotificationType.AccountUpdated
                ? await _paymentAccountService.IssueVirtualIbansAsync(owner.Id)
                : await ReceiveTransferAsync(owner, notification);
        }

        public async Task<Result<List<OwnerBankTransfer>>> GetOwnerTransfersAsync(Guid ownerId)
        {
            var transfers = await _bankTransferRepository.GetByOwnerIdAsync(ownerId) ?? [];
            if (transfers.Count == 0)
                return new List<OwnerBankTransfer>();

            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(ownerId) ?? [];
            var properties = await _propertyRepository.GetPropertiesByOwnerIdAsync(ownerId) ?? [];

            return transfers
                .OrderByDescending(t => t.ReceivedAt)
                .Select(transfer =>
                {
                    var contract = contracts.FirstOrDefault(c => c.Id == transfer.ContractId);
                    var property = properties.FirstOrDefault(p => p.Id == contract?.PropertyId);
                    return new OwnerBankTransfer(transfer, property?.Name);
                })
                .ToList();
        }

        public async Task<Result> MarkAsReviewedAsync(Guid ownerId, Guid bankTransferId)
        {
            var transfer = await _bankTransferRepository.GetByIdAsync(bankTransferId);
            if (transfer == null)
                return Result.Failure(BankTransferErrors.CouldNotFindBankTransferById);

            if (transfer.OwnerId != ownerId)
                return Result.Failure(BankTransferErrors.BankTransferDoesNotBelongToOwner);

            await _bankTransferRepository.MarkAsReviewedAsync(bankTransferId);
            return Result.Success();
        }

        private async Task<Result> ReceiveTransferAsync(Owner owner, PaymentNotification notification)
        {
            var transferResult = await _paymentAccountProvider.GetTransferAsync(
                notification.PaymentAccountId, notification.CustomerId, notification.TransactionId);
            if (!transferResult.IsSuccess)
                return Result.Failure(transferResult.Error);

            var received = transferResult.Value;
            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(owner.Id) ?? [];
            var knownTransfers = await _bankTransferRepository.GetByOwnerIdAsync(owner.Id) ?? [];

            var transfer = knownTransfers.FirstOrDefault(t => t.TransactionId == received.TransactionId);
            if (transfer == null)
            {
                var newTransfer = await AllocateAsync(owner, received, contracts, knownTransfers);
                transfer = await _bankTransferRepository.AddIfNotExistsAsync(newTransfer);
                knownTransfers.Add(transfer);
            }

            foreach (var allocation in transfer.Allocations)
            {
                var contract = contracts.FirstOrDefault(c => c.Id == allocation.ContractId);
                if (contract != null)
                    await SettleRentAsync(contract, allocation, transfer, knownTransfers);
            }

            // Last step: on failure the provider retries, and everything above is skipped when already done
            return await _paymentAccountProvider.CollectTransferAsync(notification.PaymentAccountId, received);
        }

        private async Task<BankTransfer> AllocateAsync(Owner owner, ReceivedTransfer received, List<Contract> contracts, List<BankTransfer> knownTransfers)
        {
            var receivedOn = FrenchCalendar.ToFrenchDate(received.ReceivedAt);
            var isFamilyAllowanceFund = owner.FamilyAllowanceFundIban?.CustomerId == received.CustomerId;
            var contract = contracts.FirstOrDefault(c => c.VirtualIban?.CustomerId == received.CustomerId);

            List<TransferAllocation> allocations = [];
            if (isFamilyAllowanceFund)
            {
                var rentPayments = new List<RentPayment>();
                foreach (var candidate in contracts.Where(c => c.FamilyAllowanceFundAmount > 0))
                    rentPayments.AddRange(await _rentPaymentRepository.GetByContractIdAsync(candidate.Id) ?? []);

                var tenantIds = contracts.Where(c => c.TenantId.HasValue).Select(c => c.TenantId!.Value).Distinct().ToList();
                var tenants = await _tenantRepository.GetByIdsAsync(tenantIds) ?? [];

                allocations = TransferAllocator.AllocateHousingAid(contracts, tenants, received.Reference, received.Amount, receivedOn, knownTransfers, rentPayments);
            }
            else if (contract != null)
            {
                var rentPayments = await _rentPaymentRepository.GetByContractIdAsync(contract.Id) ?? [];
                allocations = TransferAllocator.AllocateTenantTransfer(contract, received.Amount, receivedOn, knownTransfers, rentPayments);
            }

            return new BankTransfer(
                owner.Id,
                contract?.Id,
                isFamilyAllowanceFund ? BankTransferSource.FamilyAllowanceFund : BankTransferSource.Tenant,
                received.TransactionId,
                received.Amount,
                received.Reference,
                received.SenderName,
                received.SenderIbanLast4,
                received.ReceivedAt,
                allocations
            );
        }

        // Records the rent and sends the receipt once everything expected for the month has arrived
        private async Task SettleRentAsync(Contract contract, TransferAllocation allocation, BankTransfer transfer, List<BankTransfer> transfers)
        {
            if (!RentPeriod.TryParse(allocation.Period, out var period) || !RentCalculator.IsActiveDuring(contract, period))
                return;

            var housingAid = TransferAllocator.GetSettledHousingAid(
                RentCalculator.ComputeDue(contract, period),
                TransferAllocator.GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.Tenant),
                TransferAllocator.GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.FamilyAllowanceFund)
            );
            if (!housingAid.HasValue)
                return;

            // Fails when the rent is already recorded, which prevents sending the receipt twice
            var paymentResult = await _rentService.RecordRentPaymentAsync(contract.OwnerId, contract.Id, period, transfer.ReceivedAt, housingAid);
            if (!paymentResult.IsSuccess)
                return;

            // An email failure does not cancel the payment: the owner can send the receipt again from the rents page
            await _receiptService.SendReceiptAsync(contract.OwnerId, paymentResult.Value.Id);
        }
    }
}
