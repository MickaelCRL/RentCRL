using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Users
{
    public interface IOwnerRepository : IEntityRepository<Owner>
    { 
        Task<Owner> GetByEmailAsync(string email);
        Task<Owner> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, string companyName, string siren, string tradeRegisterCity);
        Task<Owner> AssignPaymentAccountAsync(Guid ownerId, string paymentAccountId);
        Task<Owner> GetByPaymentAccountIdAsync(string paymentAccountId);
        Task<Owner> AssignFamilyAllowanceFundIbanAsync(Guid ownerId, VirtualIban virtualIban);
    }
}
