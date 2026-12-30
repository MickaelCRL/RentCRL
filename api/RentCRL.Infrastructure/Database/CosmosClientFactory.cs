using Microsoft.Azure.Cosmos;

namespace RentCRL.Infrastructure.Database
{
    public static class CosmosClientFactory
    {
        public static CosmosClient Create(CosmosDbSettings settings)
        {
            return new CosmosClient(settings.EndpointUri, settings.PrimaryKey, new CosmosClientOptions
            {
                Serializer = new CosmosJsonSerializer()
            });
        }
    }
}
