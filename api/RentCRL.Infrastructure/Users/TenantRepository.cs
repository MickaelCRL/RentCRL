using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;

namespace RentCRL.Infrastructure.Users
{
    public class TenantRepository : EntityRepository<Tenant>, ITenantRepository
    {
        public TenantRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<Tenant> GetByEmailAsync(string email)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Tenant>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(u => u.Email == email && u.EntityType == nameof(Tenant))
                              .ToFeedIterator();

            var response = await feedIterator.ReadNextAsync();
            return response.SingleOrDefault();
        }

        public async Task<List<Tenant>> GetByIdsAsync(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
                return [];

            var feedIterator = GetContainer().GetItemLinqQueryable<Tenant>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(u => ids.Contains(u.Id) && u.EntityType == nameof(Tenant))
                              .ToFeedIterator();

            var results = new List<Tenant>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<Tenant> UpdateTenantAsync(Guid tenantId, string firstName, string lastName, string phoneNumber)
        {
            var stringId = tenantId.ToString();
            var patchOperations = new List<PatchOperation>
            {
                PatchOperation.Replace("/FirstName", firstName),
                PatchOperation.Replace("/LastName", lastName),
                PatchOperation.Replace("/PhoneNumber", phoneNumber),
            };

            var response = await GetContainer().PatchItemAsync<Tenant>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                patchOperations
            );

            return response;
        }
    }
}
