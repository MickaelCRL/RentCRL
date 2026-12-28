using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.Contracts;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;

namespace RentCRL.Infrastructure.Contracts
{
    public class ContractRepository : EntityRepository<Contract>, IContractRepository
    {
        public ContractRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<List<Contract>> GetContractsByOwnerIdAsync(Guid ownerId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Contract>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(c => c.OwnerId == ownerId && c.EntityType == nameof(Contract))
                              .ToFeedIterator();

            var results = new List<Contract>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<List<Contract>> GetContractsByTenantIdAsync(Guid tenantId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Contract>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(c => c.TenantId == tenantId && c.EntityType == nameof(Contract))
                              .ToFeedIterator();

            var results = new List<Contract>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<List<Contract>> GetContractsByPropertyIdAsync(Guid propertyId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Contract>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(c => c.PropertyId == propertyId && c.EntityType == nameof(Contract))
                              .ToFeedIterator();

            var results = new List<Contract>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<Contract> AssignTenantAsync(Guid contractId, Guid tenantId)
        {
            var stringId = contractId.ToString();
            var patchOperations = new List<PatchOperation>
            {
                PatchOperation.Set("/TenantId", tenantId),
            };

            var response = await GetContainer().PatchItemAsync<Contract>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                patchOperations
            );

            return response;
        }
    }
}