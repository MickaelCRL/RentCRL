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

        public async Task<Owner> UpdateOwnerAsync(Guid ownerId, string firstName, string lastName, string phoneNumber, Address address, string companyName, string siren, string tradeRegisterCity)
        {
            var stringId = ownerId.ToString();
            var patchOperations = new List<PatchOperation>
            {
                PatchOperation.Replace("/FirstName", firstName),
                PatchOperation.Replace("/LastName", lastName),
                PatchOperation.Replace("/PhoneNumber", phoneNumber),
                PatchOperation.Replace("/Address", address),
                // Set instead of Replace: owners created before companies existed have no such paths
                PatchOperation.Set("/CompanyName", companyName),
                PatchOperation.Set("/Siren", siren),
                PatchOperation.Set("/TradeRegisterCity", tradeRegisterCity),
            };

            var response = await GetContainer().PatchItemAsync<Owner>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                patchOperations
            );

            return response;
        }

        public async Task<Owner> GetByPaymentAccountIdAsync(string paymentAccountId)
        {
            var feedIterator = GetContainer().GetItemLinqQueryable<Owner>(
                              requestOptions: new QueryRequestOptions
                              {
                                  PartitionKey = null
                              })
                              .Where(u => u.PaymentAccountId == paymentAccountId && u.EntityType == nameof(Owner))
                              .ToFeedIterator();

            // Cosmos may return empty pages before the one holding the result
            while (feedIterator.HasMoreResults)
            {
                var response = await feedIterator.ReadNextAsync();
                if (response.Count > 0)
                    return response.Single();
            }

            return null;
        }

        public async Task<Owner> AssignFamilyAllowanceFundIbanAsync(Guid ownerId, VirtualIban virtualIban)
        {
            var stringId = ownerId.ToString();
            var response = await GetContainer().PatchItemAsync<Owner>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/FamilyAllowanceFundIban", virtualIban)]
            );

            return response;
        }

        public async Task<Owner> AssignPaymentAccountAsync(Guid ownerId, string paymentAccountId)
        {
            var stringId = ownerId.ToString();
            var response = await GetContainer().PatchItemAsync<Owner>(
                id: stringId,
                partitionKey: new PartitionKey(stringId),
                [PatchOperation.Set("/PaymentAccountId", paymentAccountId)]
            );

            return response;
        }
    }
}
