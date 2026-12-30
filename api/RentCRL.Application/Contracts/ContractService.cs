using RentCRL.Application.Rents;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Contracts
{
    public class ContractService : IContractService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IContractRepository _contractRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRentPaymentRepository _rentPaymentRepository;
        private readonly IBankTransferRepository _bankTransferRepository;
        private readonly IDateTimeProvider _dateTimeProvider;

        public ContractService(
            IGuidProvider guidProvider,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            IUserRepository userRepository,
            IRentPaymentRepository rentPaymentRepository,
            IBankTransferRepository bankTransferRepository,
            IDateTimeProvider dateTimeProvider
        )
        {
            _guidProvider = guidProvider;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _userRepository = userRepository;
            _rentPaymentRepository = rentPaymentRepository;
            _bankTransferRepository = bankTransferRepository;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<Result<Contract>> CreateContractAsync(Guid ownerId, Guid propertyId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, DateOnly startDate, DateOnly? endDate, string? note)
        {
            if (await IsOwnerEmailAsync(ownerId, tenantEmail))
                return ContractErrors.OwnerCannotBeTenant;

            var initialRent = new Rent(_guidProvider.NewGuid(), RentPeriod.From(startDate), rent, charges, familyAllowanceFundAmount, RentChangeReason.Initial);

            // The tenant is attached when accepting the invitation, never by the owner
            var contract = new Contract(_guidProvider.NewGuid(), ownerId, propertyId, tenantId: null, tenantEmail, [initialRent], deposit, startDate, endDate, note);
            return await _contractRepository.AddAsync(contract);
        }

        public async Task<Result<Contract>> GetContractByIdAsync(Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            return contract;
        }

        // Ending a lease is an update of its end date. Property and start date never change: they define the lease.
        public async Task<Result<Contract>> UpdateContractAsync(Guid contractId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, RentPeriod amountsApplyFrom, DateOnly? endDate, string? note)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            // The email identifies who may accept the invitation: it is fixed once the tenant has joined
            if (contract.TenantId.HasValue && !string.Equals(contract.TenantEmail, tenantEmail, StringComparison.OrdinalIgnoreCase))
                return ContractErrors.TenantAlreadyAssigned;

            if (!contract.TenantId.HasValue && await IsOwnerEmailAsync(contract.OwnerId, tenantEmail))
                return ContractErrors.OwnerCannotBeTenant;

            if (endDate.HasValue)
            {
                if (endDate <= contract.StartDate)
                    return ContractErrors.EndDateBeforeStartDate;

                // A recorded rent covering days after the end has to be cancelled first, to be prorated.
                // When it is final, the lease can still end: the owner refunds the overpaid days to the tenant.
                var rentPayments = await _rentPaymentRepository.GetByContractIdAsync(contract.Id) ?? [];
                var paymentsAfterEnd = rentPayments.Where(p => p.OccupancyEnd > endDate).ToList();
                if (paymentsAfterEnd.Count > 0)
                {
                    var transfers = await _bankTransferRepository.GetByOwnerIdAsync(contract.OwnerId) ?? [];
                    if (paymentsAfterEnd.Any(p => RentPaymentCancellation.Check(p, transfers).IsSuccess))
                        return ContractErrors.ContractHasRentPaymentsAfterEndDate;
                }
            }

            var rents = contract.Rents.ToList();
            if (!rents[^1].HasSameAmounts(rent, charges, familyAllowanceFundAmount))
                rents = RentHistory.Revise(contract, amountsApplyFrom ?? CurrentPeriod(), _guidProvider.NewGuid(), rent, charges, familyAllowanceFundAmount);
            else if (amountsApplyFrom != null)
                rents = RentHistory.MoveLastChange(contract, amountsApplyFrom);

            return await _contractRepository.UpdateContractAsync(contractId, tenantEmail, rents, deposit, endDate, note);
        }

        public async Task<Result> DeleteContractByIdAsync(Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return Result.Success();

            // Recorded rents are the accounting history of the lease: it has to be ended, not deleted
            var rentPayments = await _rentPaymentRepository.GetByContractIdAsync(contract.Id) ?? [];
            if (rentPayments.Count > 0)
                return Result.Failure(ContractErrors.ContractHasRentPayments);

            // Same for money already received, even when it does not cover a whole rent yet
            var transfers = await _bankTransferRepository.GetByOwnerIdAsync(contract.OwnerId) ?? [];
            if (transfers.Any(t => t.ContractId == contract.Id || t.Allocations.Any(a => a.ContractId == contract.Id)))
                return Result.Failure(ContractErrors.ContractHasBankTransfers);

            await _contractRepository.DeleteAsync(contract.Id);
            return Result.Success();
        }

        public async Task<Result<List<Contract>>> GetContractsByOwnerIdAsync(Guid ownerId)
        {
            var response = await _contractRepository.GetContractsByOwnerIdAsync(ownerId);
            return response ?? [];
        }

        // For the tenants who joined before the terms had to be accepted with the invitation
        public async Task<Result> AcceptTermsAsync(Guid tenantId, Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return Result.Failure(ContractErrors.CouldNotFoundContractById);

            if (contract.TenantId != tenantId)
                return Result.Failure(ContractErrors.ContractDoesNotBelongToTenant);

            // The date of the first agreement is kept: it is the proof
            if (!contract.ElectronicReceiptAcceptedAt.HasValue)
                await _contractRepository.AcceptElectronicReceiptAsync(contractId, _dateTimeProvider.UtcNow);

            return Result.Success();
        }

        public async Task<Result<List<TenantContract>>> GetTenantContractsAsync(Guid tenantId)
        {
            var contracts = await _contractRepository.GetContractsByTenantIdAsync(tenantId) ?? [];
            var tenantContracts = new List<TenantContract>();

            foreach (var contract in contracts)
            {
                var property = await _propertyRepository.GetByIdAsync(contract.PropertyId);
                if (property == null)
                    return PropertyErrors.CouldNotFoundPropertyById;

                var owner = await _userRepository.GetByIdAsync(contract.OwnerId);
                if (owner?.OwnerProfile == null)
                    return UserErrors.CouldNotFindUserWithId;

                // A change may be planned for a later month: the tenant sees what is due now
                var currentRent = RentHistory.GetRent(contract, CurrentPeriod());

                tenantContracts.Add(new TenantContract(
                    contract.Id,
                    currentRent.Amount,
                    currentRent.Charges,
                    contract.Deposit,
                    currentRent.FamilyAllowanceFundAmount,
                    contract.StartDate,
                    contract.EndDate,
                    property.Name,
                    property.Address,
                    owner.LandlordName,
                    owner.Email,
                    owner.PhoneNumber,
                    owner.OwnerProfile.Address,
                    contract.VirtualIban,
                    contract.ElectronicReceiptAcceptedAt
                ));
            }

            return tenantContracts;
        }

        private async Task<bool> IsOwnerEmailAsync(Guid ownerId, string email)
        {
            var owner = await _userRepository.GetByIdAsync(ownerId);
            return string.Equals(owner?.Email, email, StringComparison.OrdinalIgnoreCase);
        }

        private RentPeriod CurrentPeriod() => RentPeriod.From(FrenchCalendar.Today(_dateTimeProvider));
    }
}