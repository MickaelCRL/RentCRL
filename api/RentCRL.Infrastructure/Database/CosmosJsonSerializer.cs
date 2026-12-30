using Microsoft.Azure.Cosmos;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using System.Reflection;
using System.Text;

namespace RentCRL.Infrastructure.Database
{
    // Single place that decides how documents are written, so that they can be read without the code:
    // camelCase names, enums as text, months as "yyyy-MM" and days as "yyyy-MM-dd".
    public class CosmosJsonSerializer : CosmosLinqSerializer
    {
        private static readonly CamelCaseNamingStrategy NamingStrategy = new();

        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = NamingStrategy },
            Converters =
            {
                // A number is refused: it would mean nothing to someone reading the database
                new StringEnumConverter { AllowIntegerValues = false },
                new RentPeriodJsonConverter()
            }
        });

        public override T FromStream<T>(Stream stream)
        {
            if (typeof(Stream).IsAssignableFrom(typeof(T)))
                return (T)(object)stream;

            using var streamReader = new StreamReader(stream);
            using var jsonReader = new JsonTextReader(streamReader);
            return Serializer.Deserialize<T>(jsonReader);
        }

        public override Stream ToStream<T>(T input)
        {
            var stream = new MemoryStream();
            using (var streamWriter = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
            using (var jsonWriter = new JsonTextWriter(streamWriter))
            {
                Serializer.Serialize(jsonWriter, input);
            }

            stream.Position = 0;
            return stream;
        }

        // Name of a property in the LINQ queries
        public override string SerializeMemberName(MemberInfo memberInfo)
        {
            var jsonProperty = memberInfo.GetCustomAttribute<JsonPropertyAttribute>();
            return jsonProperty?.PropertyName ?? NamingStrategy.GetPropertyName(memberInfo.Name, hasSpecifiedName: false);
        }
    }
}
