using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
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

        public ContractService(
            IGuidProvider guidProvider,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            IOwnerRepository ownerRepository
        )
        {
            _guidProvider = guidProvider;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _ownerRepository = ownerRepository;
        }

        public async Task<Result<Contract>> CreateContractAsync(Guid ownerId, Guid propertyId, Guid? tenantId, string tenantEmail, decimal rent, decimal deposit, decimal familyAllowanceFundAmount, DateTimeOffset startDate, DateTimeOffset? endDate, string? note)
        {
            var contract = new Contract(_guidProvider.NewGuid(), ownerId, propertyId, tenantId, tenantEmail, rent, deposit, familyAllowanceFundAmount, startDate, endDate, note);
            return await _contractRepository.AddAsync(contract);
        }

        public async Task<Result<Contract>> GetContractByIdAsync(Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            return contract;
        }

        public async Task<Result> DeleteContractByIdAsync(Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);

            if (contract != null)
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