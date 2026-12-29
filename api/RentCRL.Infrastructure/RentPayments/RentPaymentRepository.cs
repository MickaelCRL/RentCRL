using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;
using System.Net;

namespace RentCRL.Infrastructure.RentPayments
{
    public class RentPaymentRepository : EntityRepository<RentPayment>, IRentPaymentRepository
    {
        public RentPaymentRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<RentPayment> AddIfNotExistsAsync(RentPayment rentPayment)
        {
            try
            {
                return await AddAsync(rentPayment);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
            {
                return null;
            }
        }

        public async Task<List<RentPayment>> GetByOwnerIdAsync(Guid ownerId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<RentPayment>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(p => p.OwnerId == ownerId && p.EntityType == nameof(RentPayment))
                              .ToFeedIterator();

            return await ReadAllAsync(feedIterator);
        }

        public async Task<List<RentPayment>> GetByOwnerIdAndPeriodAsync(Guid ownerId, string period)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<RentPayment>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(p => p.OwnerId == ownerId && p.Period == period && p.EntityType == nameof(RentPayment))
                              .ToFeedIterator();

            return await ReadAllAsync(feedIterator);
        }

        public async Task<List<RentPayment>> GetByTenantIdAsync(Guid tenantId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<RentPayment>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(p => p.TenantId == tenantId && p.EntityType == nameof(RentPayment))
                              .ToFeedIterator();

            return await ReadAllAsync(feedIterator);
        }

        public async Task<List<RentPayment>> GetByContractIdAsync(Guid contractId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<RentPayment>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(p => p.ContractId == contractId && p.EntityType == nameof(RentPayment))
                              .ToFeedIterator();

            return await ReadAllAsync(feedIterator);
        }

        public async Task<RentPayment> GetByContractIdAndPeriodAsync(Guid contractId, string period)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<RentPayment>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(p => p.ContractId == contractId && p.Period == period && p.EntityType == nameof(RentPayment))
                              .ToFeedIterator();

            var rentPayments = await ReadAllAsync(feedIterator);
            return rentPayments.FirstOrDefault();
        }

        public async Task<RentPayment> MarkReceiptAsDeliveredAsync(Guid rentPaymentId, DateTimeOffset deliveredAt)
        {
            var stringId = rentPaymentId.ToString();
            var response = await GetContainer().PatchItemAsync<RentPayment>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/ReceiptDeliveredAt", deliveredAt)]
            );

            return response;
        }

        public async Task<RentPayment> MarkReceiptAsEmailedAsync(Guid rentPaymentId, DateTimeOffset emailedAt)
        {
            var stringId = rentPaymentId.ToString();
            var response = await GetContainer().PatchItemAsync<RentPayment>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/ReceiptEmailedAt", emailedAt)]
            );

            return response;
        }

        private static async Task<List<RentPayment>> ReadAllAsync(FeedIterator<RentPayment> feedIterator)
        {
            var results = new List<RentPayment>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }
    }
}
