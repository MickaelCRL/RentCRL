using RentCRL.Domain;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;

namespace RentCRL.Application.Users
{
    public interface IOwnerService
    {
        // The user keeps their account and their other role when they already have one
        Task<Result<User>> CreateOwnerAsync(string auth0Id, string firstName, string lastName, string email, string phoneNumber, Address address, Company company);

        Task<Result<User>> GetOwnerByIdAsync(Guid ownerId);

        Task<Result<User>> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, Company company);
    }
}
