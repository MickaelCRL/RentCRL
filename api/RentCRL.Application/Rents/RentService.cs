using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Rents
{
    public class RentService : IRentService
    {
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IContractRepository _contractRepository;
        private readonly IRentPaymentRepository _rentPaymentRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly IBankTransferRepository _bankTransferRepository;

        public RentService(
            IDateTimeProvider dateTimeProvider,
            IContractRepository contractRepository,
            IRentPaymentRepository rentPaymentRepository,
            IPropertyRepository propertyRepository,
            ITenantRepository tenantRepository,
            IBankTransferRepository bankTransferRepository
        )
        {
            _dateTimeProvider = dateTimeProvider;
            _contractRepository = contractRepository;
            _rentPaymentRepository = rentPaymentRepository;
            _propertyRepository = propertyRepository;
            _tenantRepository = tenantRepository;
            _bankTransferRepository = bankTransferRepository;
        }

        public async Task<Result<List<RentLine>>> GetOwnerRentsAsync(Guid ownerId, RentPeriod period)
        {
            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(ownerId) ?? [];

            // Rent is tracked once the tenant has joined: the receipt needs their name
            var activeContracts = contracts
                .Where(c => c.TenantId.HasValue && RentCalculator.IsActiveDuring(c, period))
                .ToList();

            if (activeContracts.Count == 0)
                return new List<RentLine>();

            var payments = await _rentPaymentRepository.GetByOwnerIdAndPeriodAsync(ownerId, period.ToString()) ?? [];
            var paymentsByContract = payments.ToDictionary(p => p.ContractId);

            var properties = await _propertyRepository.GetPropertiesByOwnerIdAsync(ownerId) ?? [];
            var tenantIds = activeContracts.Select(c => c.TenantId!.Value).Distinct().ToList();
            var tenants = await _tenantRepository.GetByIdsAsync(tenantIds) ?? [];

            var transfers = await _bankTransferRepository.GetByOwnerIdAsync(ownerId) ?? [];
            var today = FrenchCalendar.Today(_dateTimeProvider);

            return activeContracts
                .Select(contract =>
                {
                    var property = properties.FirstOrDefault(p => p.Id == contract.PropertyId);
                    var tenant = tenants.FirstOrDefault(t => t.Id == contract.TenantId);
                    paymentsByContract.TryGetValue(contract.Id, out var payment);

                    return payment != null
                        ? ToRentLine(contract, property, tenant, payment, transfers)
                        : ToRentLine(contract, property, tenant, period, today, transfers);
                })
                .OrderBy(line => line.PropertyName)
                .ToList();
        }

        public async Task<Result<List<RentLine>>> GetOwnerUnpaidRentsAsync(Guid ownerId)
        {
            var contracts = (await _contractRepository.GetContractsByOwnerIdAsync(ownerId) ?? [])
                .Where(c => c.TenantId.HasValue)
                .ToList();

            if (contracts.Count == 0)
                return new List<RentLine>();

            var payments = await _rentPaymentRepository.GetByOwnerIdAsync(ownerId) ?? [];
            var paidRents = payments.Select(p => (p.ContractId, p.Period)).ToHashSet();

            var properties = await _propertyRepository.GetPropertiesByOwnerIdAsync(ownerId) ?? [];
            var tenantIds = contracts.Select(c => c.TenantId!.Value).Distinct().ToList();
            var tenants = await _tenantRepository.GetByIdsAsync(tenantIds) ?? [];

            var transfers = await _bankTransferRepository.GetByOwnerIdAsync(ownerId) ?? [];
            var today = FrenchCalendar.Today(_dateTimeProvider);
            var lines = new List<RentLine>();

            foreach (var contract in contracts)
            {
                var property = properties.FirstOrDefault(p => p.Id == contract.PropertyId);
                var tenant = tenants.FirstOrDefault(t => t.Id == contract.TenantId);

                lines.AddRange(GetTrackedPeriods(contract, today)
                    .Where(period => !paidRents.Contains((contract.Id, period.ToString())))
                    .Select(period => ToRentLine(contract, property, tenant, period, today, transfers)));
            }

            return lines
                .OrderBy(line => line.Period)
                .ThenBy(line => line.PropertyName)
                .ToList();
        }

        public async Task<Result<RentPayment>> RecordRentPaymentAsync(
            Guid ownerId,
            Guid contractId,
            RentPeriod period,
            DateTimeOffset paidAt,
            decimal? familyAllowanceFundAmount
        )
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            if (contract.OwnerId != ownerId)
                return ContractErrors.ContractDoesNotBelongToOwner;

            if (!contract.TenantId.HasValue)
                return RentPaymentErrors.ContractHasNoTenant;

            if (!RentCalculator.IsActiveDuring(contract, period))
                return RentPaymentErrors.ContractNotActiveForPeriod;

            if (FrenchCalendar.ToFrenchDate(paidAt) > FrenchCalendar.Today(_dateTimeProvider))
                return RentPaymentErrors.PaidAtInFuture;

            var existingPayment = await _rentPaymentRepository.GetByContractIdAndPeriodAsync(contractId, period.ToString());
            if (existingPayment != null)
                return RentPaymentErrors.RentAlreadyPaid;

            var due = RentCalculator.ComputeDue(contract, period);

            // Housing aid varies from month to month: the owner confirms the amount actually received
            var housingAid = familyAllowanceFundAmount ?? due.FamilyAllowanceFundAmount;
            if (housingAid < 0 || housingAid > due.Total)
                return RentPaymentErrors.InvalidFamilyAllowanceFundAmount;

            var rentPayment = new RentPayment(
                contract.Id,
                contract.OwnerId,
                contract.TenantId.Value,
                contract.PropertyId,
                period.ToString(),
                ToUtcMidnight(due.OccupancyStart),
                ToUtcMidnight(due.OccupancyEnd),
                due.Rent,
                due.Charges,
                housingAid,
                paidAt
            );

            var recordedPayment = await _rentPaymentRepository.AddIfNotExistsAsync(rentPayment);
            if (recordedPayment == null)
                return RentPaymentErrors.RentAlreadyPaid;

            return recordedPayment;
        }

        public async Task<Result> DeleteRentPaymentAsync(Guid ownerId, Guid rentPaymentId)
        {
            var rentPayment = await _rentPaymentRepository.GetByIdAsync(rentPaymentId);
            if (rentPayment == null)
                return Result.Failure(RentPaymentErrors.CouldNotFoundRentPaymentById);

            if (rentPayment.OwnerId != ownerId)
                return Result.Failure(RentPaymentErrors.RentPaymentDoesNotBelongToUser);

            var transfers = await _bankTransferRepository.GetByOwnerIdAsync(ownerId) ?? [];
            var cancellation = RentPaymentCancellation.Check(rentPayment, transfers);
            if (!cancellation.IsSuccess)
                return cancellation;

            await _rentPaymentRepository.DeleteAsync(rentPaymentId);
            return Result.Success();
        }

        public async Task<Result<List<TenantRentPayment>>> GetTenantRentPaymentsAsync(Guid tenantId)
        {
            var payments = await _rentPaymentRepository.GetByTenantIdAsync(tenantId) ?? [];
            var propertyNames = new Dictionary<Guid, string>();

            foreach (var propertyId in payments.Select(p => p.PropertyId).Distinct())
            {
                var property = await _propertyRepository.GetByIdAsync(propertyId);
                propertyNames[propertyId] = property?.Name ?? string.Empty;
            }

            return payments
                .OrderByDescending(p => p.Period)
                .Select(p => new TenantRentPayment(
                    p.Id,
                    p.Period,
                    propertyNames[p.PropertyId],
                    p.Rent,
                    p.Charges,
                    p.FamilyAllowanceFundAmount,
                    p.PaidAt
                ))
                .ToList();
        }

        private static RentLine ToRentLine(Contract contract, Property property, Tenant tenant, RentPayment payment, List<BankTransfer> transfers)
        {
            return new RentLine(
                contract.Id,
                contract.PropertyId,
                property?.Name ?? string.Empty,
                contract.TenantId!.Value,
                tenant?.FirstName ?? string.Empty,
                tenant?.LastName ?? string.Empty,
                payment.Period,
                DateOnly.FromDateTime(payment.OccupancyStart.Date),
                DateOnly.FromDateTime(payment.OccupancyEnd.Date),
                payment.Rent,
                payment.Charges,
                payment.FamilyAllowanceFundAmount,
                RentStatus.Paid,
                payment.Id,
                payment.PaidAt,
                ReceiptDeliveredAt: payment.ReceiptDeliveredAt,
                ReceiptEmailedAt: payment.ReceiptEmailedAt,
                CanBeCancelled: RentPaymentCancellation.Check(payment, transfers).IsSuccess,
                IsElectronicReceiptAccepted: contract.ElectronicReceiptAcceptedAt.HasValue
            );
        }

        private static RentLine ToRentLine(Contract contract, Property property, Tenant tenant, RentPeriod period, DateOnly today, List<BankTransfer> transfers)
        {
            var due = RentCalculator.ComputeDue(contract, period);
            var tenantAmount = TransferAllocator.GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.Tenant);
            var housingAid = TransferAllocator.GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.FamilyAllowanceFund);
            var isWaitingForHousingAid = tenantAmount > 0 && tenantAmount >= due.TenantAmount && housingAid < due.FamilyAllowanceFundAmount;

            return new RentLine(
                contract.Id,
                contract.PropertyId,
                property?.Name ?? string.Empty,
                contract.TenantId!.Value,
                tenant?.FirstName ?? string.Empty,
                tenant?.LastName ?? string.Empty,
                period.ToString(),
                due.OccupancyStart,
                due.OccupancyEnd,
                due.Rent,
                due.Charges,
                due.FamilyAllowanceFundAmount,
                isWaitingForHousingAid ? RentStatus.WaitingForHousingAid : RentCalculator.GetStatus(period, isPaid: false, today),
                null,
                null,
                tenantAmount,
                housingAid
            );
        }

        // The months before the lease was entered in RentCRL were paid outside of it: they are not reported as unpaid
        private static List<RentPeriod> GetTrackedPeriods(Contract contract, DateOnly today)
        {
            var start = DateOnly.FromDateTime(contract.StartDate.Date);
            var created = contract.Created.HasValue ? FrenchCalendar.ToFrenchDate(contract.Created.Value) : start;
            var last = RentPeriod.From(today).Next();

            var periods = new List<RentPeriod>();
            for (var period = RentPeriod.From(created > start ? created : start); period.FirstDay <= last.FirstDay; period = period.Next())
            {
                if (RentCalculator.IsActiveDuring(contract, period))
                    periods.Add(period);
            }

            return periods;
        }

        private static DateTimeOffset ToUtcMidnight(DateOnly date)
        {
            return new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }
    }
}
