using System.Globalization;

namespace RentCRL.Domain.RentPayments
{
    // A rental month, stored as "yyyy-MM"
    public record RentPeriod : IComparable<RentPeriod>
    {
        private const string Format = "yyyy-MM";

        public int Year { get; }
        public int Month { get; }

        public RentPeriod(int year, int month)
        {
            if (year < 2000 || year > 2100)
                throw new ArgumentOutOfRangeException(nameof(year));

            if (month < 1 || month > 12)
                throw new ArgumentOutOfRangeException(nameof(month));

            Year = year;
            Month = month;
        }

        public DateOnly FirstDay => new(Year, Month, 1);
        public DateOnly LastDay => FirstDay.AddMonths(1).AddDays(-1);
        public int DaysInMonth => DateTime.DaysInMonth(Year, Month);

        public RentPeriod Next() => From(FirstDay.AddMonths(1));
        public RentPeriod Previous() => From(FirstDay.AddMonths(-1));

        public int CompareTo(RentPeriod other) => other is null ? 1 : FirstDay.CompareTo(other.FirstDay);

        public static bool operator <(RentPeriod left, RentPeriod right) => left.CompareTo(right) < 0;
        public static bool operator >(RentPeriod left, RentPeriod right) => left.CompareTo(right) > 0;
        public static bool operator <=(RentPeriod left, RentPeriod right) => left.CompareTo(right) <= 0;
        public static bool operator >=(RentPeriod left, RentPeriod right) => left.CompareTo(right) >= 0;

        public static bool TryParse(string? value, out RentPeriod period)
        {
            period = null;

            if (!DateTime.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return false;

            if (date.Year < 2000 || date.Year > 2100)
                return false;

            period = new RentPeriod(date.Year, date.Month);
            return true;
        }

        public static RentPeriod From(DateOnly date) => new(date.Year, date.Month);

        public override string ToString() => $"{Year:D4}-{Month:D2}";
    }
}
