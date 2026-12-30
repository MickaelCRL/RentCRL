using RentCRL.Domain.Base;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public class UserService : IUserService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IUserRepository _userRepository;

        public UserService(IGuidProvider guidProvider, IUserRepository userRepository)
        {
            _guidProvider = guidProvider;
            _userRepository = userRepository;
        }

        public async Task<Result<User>> GetUserByEmailAsync(string email)
        {
            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                return UserErrors.CouldNotFindUserWithEmail;
            }

            return user;
        }

        public async Task<Result<User>> CreateUserAsync(string auth0Id, string firstName, string lastName, string email, string phoneNumber)
        {
            // An email belongs to a single account, whatever its roles
            var user = await _userRepository.GetByEmailAsync(email);
            if (user != null)
                return UserErrors.EmailAlreadyExists;

            var newUser = new User(_guidProvider.NewGuid(), auth0Id, firstName, lastName, email, phoneNumber, []);
            return await _userRepository.AddAsync(newUser);
        }
    }
}
