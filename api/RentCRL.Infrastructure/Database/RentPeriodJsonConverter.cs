using Newtonsoft.Json;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Infrastructure.Database
{
    public class RentPeriodJsonConverter : JsonConverter<RentPeriod>
    {
        public override void WriteJson(JsonWriter writer, RentPeriod value, JsonSerializer serializer)
        {
            writer.WriteValue(value?.ToString());
        }

        public override RentPeriod ReadJson(JsonReader reader, Type objectType, RentPeriod existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            if (!RentPeriod.TryParse(reader.Value as string, out var period))
                throw new JsonSerializationException($"'{reader.Value}' is not a month in the yyyy-MM format.");

            return period;
        }
    }
}
