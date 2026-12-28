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
        private readonly IOwnerRepository _ownerRepository;
        private readonly IRentPaymentRepository _rentPaymentRepository;

        public ContractService(
            IGuidProvider guidProvider,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            IOwnerRepository ownerRepository,
            IRentPaymentRepository rentPaymentRepository
        )
        {
            _guidProvider = guidProvider;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _ownerRepository = ownerRepository;
            _rentPaymentRepository = rentPaymentRepository;
        }

        public async Task<Result<Contract>> CreateContractAsync(Guid ownerId, Guid propertyId, Guid? tenantId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, DateTimeOffset startDate, DateTimeOffset? endDate, string? note)
        {
            var contract = new Contract(_guidProvider.NewGuid(), ownerId, propertyId, tenantId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, startDate, endDate, note);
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
        public async Task<Result<Contract>> UpdateContractAsync(Guid contractId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, DateTimeOffset? endDate, string? note)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            // The email identifies who may accept the invitation: it is fixed once the tenant has joined
            if (contract.TenantId.HasValue && !string.Equals(contract.TenantEmail, tenantEmail, StringComparison.OrdinalIgnoreCase))
                return ContractErrors.TenantAlreadyAssigned;

            if (endDate.HasValue)
            {
                if (endDate.Value.Date <= contract.StartDate.Date)
                    return ContractErrors.EndDateBeforeStartDate;

                // A recorded rent covering days after the end would leave a wrong receipt: it has to be cancelled first
                var rentPayments = await _rentPaymentRepository.GetByContractIdAsync(contract.Id) ?? [];
                if (rentPayments.Any(p => p.OccupancyEnd.Date > endDate.Value.Date))
                    return ContractErrors.ContractHasRentPaymentsAfterEndDate;
            }

            return await _contractRepository.UpdateContractAsync(contractId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, endDate, note);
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

            await _contractRepository.DeleteAsync(contract.Id);
            return Result.Success();
        }

        public async Task<Result<List<Contract>>> GetContractsByOwnerIdAsync(Guid ownerId)
        {
            var response = await _contractRepository.GetContractsByOwnerIdAsync(ownerId);
            return response ?? [];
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

                var owner = await _ownerRepository.GetByIdAsync(contract.OwnerId);
                if (owner == null)
                    return UserErrors.CouldNotFindUserWithId;

                tenantContracts.Add(new TenantContract(
                    contract.Id,
                    contract.Rent,
                    contract.Charges,
                    contract.Deposit,
                    contract.FamilyAllowanceFundAmount,
                    contract.StartDate,
                    contract.EndDate,
                    property.Name,
                    property.Address,
                    owner.FirstName,
                    owner.LastName,
                    owner.Email,
                    owner.PhoneNumber,
                    owner.Address
                ));
            }

            return tenantContracts;
        }
    }
}