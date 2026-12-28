using RentCRL.Domain.Contracts;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public class TenantService : ITenantService
    {
        private readonly ITenantRepository _tenantRepository;
        private readonly IContractRepository _contractRepository;

        public TenantService(ITenantRepository tenantRepository, IContractRepository contractRepository)
        {
            _tenantRepository = tenantRepository;
            _contractRepository = contractRepository;
        }

        public async Task<Result<Tenant>> GetTenantByIdAsync(Guid tenantId)
        {
            var tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant == null)
                return UserErrors.CouldNotFindUserWithId;

            return tenant;
        }

        // Tenants who accepted an invitation on one of the owner's contracts
        public async Task<Result<List<Tenant>>> GetTenantsByOwnerIdAsync(Guid ownerId)
        {
            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(ownerId) ?? [];

            var tenantIds = contracts
                .Where(c => c.TenantId.HasValue)
                .Select(c => c.TenantId!.Value)
                .Distinct()
                .ToList();

            if (tenantIds.Count == 0)
                return new List<Tenant>();

            var tenants = await _tenantRepository.GetByIdsAsync(tenantIds);
            return tenants ?? [];
        }

        public async Task<Result<Tenant>> UpdateTenantAsync(Guid tenantId, string firstName, string lastName, string phoneNumber)
        {
            var tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant == null)
                return UserErrors.CouldNotFindUserWithId;

            return await _tenantRepository.UpdateTenantAsync(tenantId, firstName, lastName, phoneNumber);
        }
    }
}
