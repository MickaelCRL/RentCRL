using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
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

        public async Task<Contract> AssignVirtualIbanAsync(Guid contractId, VirtualIban virtualIban)
        {
            var stringId = contractId.ToString();
            var response = await GetContainer().PatchItemAsync<Contract>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/VirtualIban", virtualIban)]
            );

            return response;
        }

        public async Task<Contract> AcceptElectronicReceiptAsync(Guid contractId, DateTimeOffset acceptedAt)
        {
            var stringId = contractId.ToString();
            var response = await GetContainer().PatchItemAsync<Contract>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/ElectronicReceiptAcceptedAt", acceptedAt)]
            );

            return response;
        }

        public async Task<Contract> UpdateContractAsync(Guid contractId, string tenantEmail, decimal rent, decimal charges, decimal deposit, decimal familyAllowanceFundAmount, List<PreviousRent> previousRents, DateTimeOffset? endDate, string note)
        {
            var stringId = contractId.ToString();
            // Set instead of Replace: contracts created before charges or rent changes existed have no such paths
            var patchOperations = new List<PatchOperation>
            {
                PatchOperation.Set("/TenantEmail", tenantEmail),
                PatchOperation.Set("/Rent", rent),
                PatchOperation.Set("/Charges", charges),
                PatchOperation.Set("/Deposit", deposit),
                PatchOperation.Set("/FamilyAllowanceFundAmount", familyAllowanceFundAmount),
                PatchOperation.Set("/PreviousRents", previousRents),
                PatchOperation.Set("/EndDate", endDate),
                PatchOperation.Set("/Note", note),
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