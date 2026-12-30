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

        // Leases waiting for this tenant to accept the invitation
        public async Task<List<Contract>> GetPendingContractsByTenantEmailAsync(string tenantEmail)
        {
            var lowerCaseEmail = tenantEmail.ToLowerInvariant();
            var feedIterator = GetContainer().GetItemLinqQueryable<Contract>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(c => c.TenantEmail.ToLower() == lowerCaseEmail && c.TenantId == null && c.EntityType == nameof(Contract))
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
            return await PatchAsync(contractId,
            [
                PatchOperation.Set("/tenantId", tenantId),
            ]);
        }

        public async Task<Contract> AssignVirtualIbanAsync(Guid contractId, VirtualIban virtualIban)
        {
            return await PatchAsync(contractId, [PatchOperation.Set("/virtualIban", virtualIban)]);
        }

        public async Task<Contract> AcceptElectronicReceiptAsync(Guid contractId, DateTimeOffset acceptedAt)
        {
            return await PatchAsync(contractId, [PatchOperation.Set("/electronicReceiptAcceptedAt", acceptedAt)]);
        }

        public async Task<Contract> UpdateContractAsync(Guid contractId, string tenantEmail, List<Rent> rents, decimal deposit, DateOnly? endDate, string note)
        {
            return await PatchAsync(contractId,
            [
                PatchOperation.Set("/tenantEmail", tenantEmail),
                PatchOperation.Set("/rents", rents),
                PatchOperation.Set("/deposit", deposit),
                PatchOperation.Set("/endDate", endDate),
                PatchOperation.Set("/note", note),
            ]);
        }
    }
}