using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public interface IUserService
    {
        Task<Result<User>> GetUserByEmailAsync(string email);

        // Profile shared by owners and tenants: the roles come with what the user does next
        Task<Result<User>> CreateUserAsync(string auth0Id, string firstName, string lastName, string email, string phoneNumber);
    }
}
