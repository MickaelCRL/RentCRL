namespace RentCRL.Domain.Base
{
    public interface IDateTimeProvider
    {
        DateTimeOffset UtcNow { get; }
    }
}
