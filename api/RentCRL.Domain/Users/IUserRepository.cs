using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Users
{
    public interface IUserRepository : IEntityRepository<User>
    {
        Task<User> GetByEmailAsync(string email);
        Task<List<User>> GetByIdsAsync(List<Guid> ids);
        Task<User> GetByPaymentAccountIdAsync(string paymentAccountId);
        Task<User> UpdateUserAsync(Guid userId, string firstName, string lastName, string phoneNumber);
        Task<User> AddTenantRoleAsync(Guid userId);

        // The user becomes an owner: the role and the profile are always added together
        Task<User> AddOwnerProfileAsync(Guid userId, string firstName, string lastName, string phoneNumber, OwnerProfile ownerProfile);
        Task<User> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, Company company);
        Task<User> AssignPaymentAccountAsync(Guid ownerId, string paymentAccountId);
        Task<User> AssignFamilyAllowanceFundIbanAsync(Guid ownerId, VirtualIban virtualIban);
    }
}
