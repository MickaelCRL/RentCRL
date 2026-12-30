using RentCRL.Domain;
using RentCRL.Domain.Base;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public class OwnerService : IOwnerService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IUserRepository _userRepository;

        public OwnerService(IGuidProvider guidProvider, IUserRepository userRepository)
        {
            _guidProvider = guidProvider;
            _userRepository = userRepository;
        }

        public async Task<Result<User>> CreateOwnerAsync(string auth0Id, string firstName, string lastName, string email, string phoneNumber, Address address, Company company)
        {
            var ownerProfile = new OwnerProfile(address, company);

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                var newOwner = new User(_guidProvider.NewGuid(), auth0Id, firstName, lastName, email, phoneNumber, [Role.Owner], ownerProfile);
                return await _userRepository.AddAsync(newOwner);
            }

            if (user.IsOwner)
                return UserErrors.OwnerProfileAlreadyExists;

            return await _userRepository.AddOwnerProfileAsync(user.Id, firstName, lastName, phoneNumber, ownerProfile);
        }

        public async Task<Result<User>> GetOwnerByIdAsync(Guid ownerId)
        {
            var owner = await _userRepository.GetByIdAsync(ownerId);
            if (owner?.OwnerProfile == null)
                return UserErrors.CouldNotFindUserWithId;

            return owner;
        }

        public async Task<Result<User>> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, Company company)
        {
            var owner = await _userRepository.GetByIdAsync(ownerId);
            if (owner?.OwnerProfile == null)
                return UserErrors.CouldNotFindUserWithId;

            var profile = owner.OwnerProfile;
            var isLegalIdentityChanged = profile.Company?.Name != company?.Name || profile.Company?.Siren != company?.Siren;

            if (isLegalIdentityChanged && profile.IsLegalIdentityLocked)
                return UserErrors.LegalIdentityLocked;

            // The provider cannot turn a person into a company: an account not in use yet is left behind for a new one
            if (isLegalIdentityChanged && profile.PaymentAccountId != null)
                await _userRepository.AssignPaymentAccountAsync(ownerId, null);

            return await _userRepository.UpdateOwnerAsync(ownerId, firstName, lastName, phoneNumber, address, company);
        }
    }
}
