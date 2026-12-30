using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;

namespace RentCRL.Infrastructure.Users
{
    public class UserRepository : EntityRepository<Domain.Users.User>, IUserRepository
    {
        public UserRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<Domain.Users.User> GetByEmailAsync(string email)
        {
            var feedIterator = GetContainer()
                .GetItemLinqQueryable<Domain.Users.User>(requestOptions: new QueryRequestOptions
                {
                    PartitionKey = null
                })
                .Where(u => u.Email == email && u.EntityType == nameof(Domain.Users.User))
                .ToFeedIterator();

            return await ReadSingleOrDefaultAsync(feedIterator);
        }

        public async Task<List<Domain.Users.User>> GetByIdsAsync(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
                return [];

            var feedIterator = GetContainer()
                .GetItemLinqQueryable<Domain.Users.User>(requestOptions: new QueryRequestOptions
                {
                    PartitionKey = null
                })
                .Where(u => ids.Contains(u.Id) && u.EntityType == nameof(Domain.Users.User))
                .ToFeedIterator();

            var results = new List<Domain.Users.User>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<Domain.Users.User> GetByPaymentAccountIdAsync(string paymentAccountId)
        {
            var feedIterator = GetContainer()
                .GetItemLinqQueryable<Domain.Users.User>(requestOptions: new QueryRequestOptions
                {
                    PartitionKey = null
                })
                .Where(u => u.OwnerProfile.PaymentAccountId == paymentAccountId && u.EntityType == nameof(Domain.Users.User))
                .ToFeedIterator();

            return await ReadSingleOrDefaultAsync(feedIterator);
        }

        public async Task<Domain.Users.User> UpdateUserAsync(Guid userId, string firstName, string lastName, string phoneNumber)
        {
            return await PatchAsync(userId,
            [
                PatchOperation.Replace("/firstName", firstName),
                PatchOperation.Replace("/lastName", lastName),
                PatchOperation.Replace("/phoneNumber", phoneNumber),
            ]);
        }

        public async Task<Domain.Users.User> AddTenantRoleAsync(Guid userId)
        {
            return await PatchAsync(userId, [PatchOperation.Add("/roles/-", Role.Tenant)]);
        }

        public async Task<Domain.Users.User> AddOwnerProfileAsync(Guid userId, string firstName, string lastName, string phoneNumber, OwnerProfile ownerProfile)
        {
            return await PatchAsync(userId,
            [
                PatchOperation.Replace("/firstName", firstName),
                PatchOperation.Replace("/lastName", lastName),
                PatchOperation.Replace("/phoneNumber", phoneNumber),
                PatchOperation.Add("/roles/-", Role.Owner),
                PatchOperation.Set("/ownerProfile", ownerProfile),
            ]);
        }

        public async Task<Domain.Users.User> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, Company company)
        {
            return await PatchAsync(ownerId,
            [
                PatchOperation.Replace("/firstName", firstName),
                PatchOperation.Replace("/lastName", lastName),
                PatchOperation.Replace("/phoneNumber", phoneNumber),
                PatchOperation.Set("/ownerProfile/address", address),
                PatchOperation.Set("/ownerProfile/company", company),
            ]);
        }

        public async Task<Domain.Users.User> AssignPaymentAccountAsync(Guid ownerId, string paymentAccountId)
        {
            return await PatchAsync(ownerId, [PatchOperation.Set("/ownerProfile/paymentAccountId", paymentAccountId)]);
        }

        public async Task<Domain.Users.User> AssignFamilyAllowanceFundIbanAsync(Guid ownerId, VirtualIban virtualIban)
        {
            return await PatchAsync(ownerId, [PatchOperation.Set("/ownerProfile/familyAllowanceFundIban", virtualIban)]);
        }
    }
}
