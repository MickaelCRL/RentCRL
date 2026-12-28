using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;

namespace RentCRL.Infrastructure.RentPayments
{
    public class RentPaymentRepository : EntityRepository<RentPayment>, IRentPaymentRepository
    {
        public RentPaymentRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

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

            var response = await feedIterator.ReadNextAsync();
            return response.FirstOrDefault();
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
