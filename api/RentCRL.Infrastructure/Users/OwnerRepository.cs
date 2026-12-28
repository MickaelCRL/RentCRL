using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;

namespace RentCRL.Infrastructure.Users
{
    public class OwnerRepository : EntityRepository<Owner>, IOwnerRepository
    {
        public OwnerRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<Owner> GetByEmailAsync(string email)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Owner>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(u => u.Email == email && u.EntityType == nameof(Owner))
                              .ToFeedIterator();

            var response = await feedIterator.ReadNextAsync();
            return response.SingleOrDefault();
        }

        public async Task<Owner> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address)
        {
            var stringId = ownerId.ToString();
            var patchOperations = new List<PatchOperation>
            {
                PatchOperation.Replace("/FirstName", firstName),
                PatchOperation.Replace("/LastName", lastName),
                PatchOperation.Replace("/PhoneNumber", phoneNumber),
                PatchOperation.Replace("/Address", address),
            };

            var response = await GetContainer().PatchItemAsync<Owner>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                patchOperations
            );

            return response;
        }
    }
}
