using RentCRL.Domain;
using RentCRL.Domain.Base;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public class OwnerService : IOwnerService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IOwnerRepository _ownerRepository;
        private readonly IUserRepository _userRepository;

        public OwnerService(IGuidProvider guidProvider, IOwnerRepository ownerRepository, IUserRepository userRepository)
        {
            _guidProvider = guidProvider;
            _ownerRepository = ownerRepository;
            _userRepository = userRepository;
        }

        public async Task<Result<Owner>> CreateOwnerAsync(string auth0Id, string firstName, string lastName, string email, string phoneNumber, Address address, string companyName, string siren, string tradeRegisterCity)
        {
            // An email belongs to a single account, owner or tenant
            var user = await _userRepository.GetByEmailAsync(email);
            if (user != null)
                return UserErrors.EmailAlreadyExists;

            var newOwner = new Owner(_guidProvider.NewGuid(), auth0Id, firstName, lastName, email, phoneNumber, address, companyName, siren, tradeRegisterCity);
            var response = await _ownerRepository.AddAsync(newOwner);

            return response;
        }

        public async Task<Result<Owner>> GetOwnerByIdAsync(Guid ownerId)
        {
            var owner = await _ownerRepository.GetByIdAsync(ownerId);
            if (owner == null)
                return UserErrors.CouldNotFindUserWithId;

            return owner;
        }

        public async Task<Result<Owner>> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, string companyName, string siren, string tradeRegisterCity)
        {
            var owner = await _ownerRepository.GetByIdAsync(ownerId);
            if (owner == null)
                return UserErrors.CouldNotFindUserWithId;

            var isLegalIdentityChanged = (owner.CompanyName ?? string.Empty) != (companyName ?? string.Empty)
                || (owner.Siren ?? string.Empty) != (siren ?? string.Empty);

            if (isLegalIdentityChanged && owner.IsLegalIdentityLocked)
                return UserErrors.LegalIdentityLocked;

            // The provider cannot turn a person into a company: an account not in use yet is left behind for a new one
            if (isLegalIdentityChanged && owner.PaymentAccountId != null)
                await _ownerRepository.AssignPaymentAccountAsync(ownerId, null);

            return await _ownerRepository.UpdateOwnerAsync(ownerId, firstName, lastName, phoneNumber, address, companyName, siren, tradeRegisterCity);
        }
    }
}
