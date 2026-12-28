using RentCRL.Domain.Base;

namespace RentCRL.Domain.Users
{
    public interface IOwnerRepository : IEntityRepository<Owner>
    { 
        Task<Owner> GetByEmailAsync(string email);
        Task<Owner> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address);
    }
}
