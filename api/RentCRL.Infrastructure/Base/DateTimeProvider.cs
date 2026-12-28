using RentCRL.Domain.Base;

namespace RentCRL.Infrastructure.Base
{
    public class DateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
