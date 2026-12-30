using RentCRL.Domain.Contracts;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public class TenantService : ITenantService
    {
        private readonly IUserRepository _userRepository;
        private readonly IContractRepository _contractRepository;

        public TenantService(IUserRepository userRepository, IContractRepository contractRepository)
        {
            _userRepository = userRepository;
            _contractRepository = contractRepository;
        }

        public async Task<Result<User>> GetTenantByIdAsync(Guid tenantId)
        {
            var tenant = await _userRepository.GetByIdAsync(tenantId);
            if (tenant == null || !tenant.IsTenant)
                return UserErrors.CouldNotFindUserWithId;

            return tenant;
        }

        // Tenants who accepted an invitation on one of the owner's contracts
        public async Task<Result<List<User>>> GetTenantsByOwnerIdAsync(Guid ownerId)
        {
            var contracts = await _contractRepository.GetContractsByOwnerIdAsync(ownerId) ?? [];

            var tenantIds = contracts
                .Where(c => c.TenantId.HasValue)
                .Select(c => c.TenantId!.Value)
                .Distinct()
                .ToList();

            if (tenantIds.Count == 0)
                return new List<User>();

            var tenants = await _userRepository.GetByIdsAsync(tenantIds);
            return tenants ?? [];
        }

        public async Task<Result<User>> UpdateTenantAsync(Guid tenantId, string firstName, string lastName, string phoneNumber)
        {
            var tenant = await _userRepository.GetByIdAsync(tenantId);
            if (tenant == null || !tenant.IsTenant)
                return UserErrors.CouldNotFindUserWithId;

            return await _userRepository.UpdateUserAsync(tenantId, firstName, lastName, phoneNumber);
        }
    }
}
