using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using RentCRL.Domain.BankTransfers;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Database;
using Serilog;
using System.Net;

namespace RentCRL.Infrastructure.BankTransfers
{
    public class BankTransferRepository : EntityRepository<BankTransfer>, IBankTransferRepository
    {
        public BankTransferRepository(CosmosDbSettings cosmosDbSettings, CosmosClient cosmosClient, ILogger logger)
            : base(cosmosDbSettings, cosmosClient, logger)
        { }

        public async Task<List<BankTransfer>> GetByOwnerIdAsync(Guid ownerId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<BankTransfer>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(t => t.OwnerId == ownerId && t.EntityType == nameof(BankTransfer))
                              .ToFeedIterator();

            var results = new List<BankTransfer>();

            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                results.AddRange(response);
            }

            return results;
        }

        public async Task<BankTransfer> AddIfNotExistsAsync(BankTransfer bankTransfer)
        {
            try
            {
                return await AddAsync(bankTransfer);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
            {
                var stringId = bankTransfer.Id.ToString();
                return await GetContainer().ReadItemAsync<BankTransfer>(stringId, new PartitionKey(stringId));
            }
        }

        public async Task<BankTransfer> AllocateAsync(Guid bankTransferId, List<TransferAllocation> allocations)
        {
            var stringId = bankTransferId.ToString();
            var response = await GetContainer().PatchItemAsync<BankTransfer>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/Allocations", allocations)]
            );

            return response;
        }

        public async Task<BankTransfer> MarkAsReviewedAsync(Guid bankTransferId)
        {
            var stringId = bankTransferId.ToString();
            var response = await GetContainer().PatchItemAsync<BankTransfer>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/IsReviewed", true)]
            );

            return response;
        }
    }
}
