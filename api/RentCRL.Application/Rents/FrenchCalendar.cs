using RentCRL.Domain.Base;

namespace RentCRL.Application.Rents
{
    // Rent dates (due day, late status, receipt date) follow the French calendar, not UTC
    public static class FrenchCalendar
    {
        private static readonly TimeZoneInfo ParisTimeZone = FindParisTimeZone();

        public static DateOnly Today(IDateTimeProvider dateTimeProvider)
        {
            return ToFrenchDate(dateTimeProvider.UtcNow);
        }

        public static DateOnly ToFrenchDate(DateTimeOffset date)
        {
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(date, ParisTimeZone).DateTime);
        }

        private static TimeZoneInfo FindParisTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.Utc;
            }
        }
    }
}
