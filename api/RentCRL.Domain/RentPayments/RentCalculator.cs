using RentCRL.Domain.Contracts;

namespace RentCRL.Domain.RentPayments
{
    // Rent rules applied to French residential leases (French law no. 89-462 of 6 July 1989)
    public static class RentCalculator
    {
        // Rent is usually payable in advance at the beginning of the month: unpaid after this day, it is late
        public const int DueDay = 5;

        public static bool IsActiveDuring(Contract contract, RentPeriod period)
        {
            var start = DateOnly.FromDateTime(contract.StartDate.Date);
            var end = contract.EndDate.HasValue ? DateOnly.FromDateTime(contract.EndDate.Value.Date) : DateOnly.MaxValue;

            return start <= period.LastDay && end >= period.FirstDay;
        }

        // Moving in or out during the month: rent and charges are due prorata temporis (days occupied / days in month).
        // Housing aid (APL/ALS) starts the month after moving in, so it is not suggested for the first month:
        // the owner can still adjust it when recording the payment.
        public static RentDue ComputeDue(Contract contract, RentPeriod period)
        {
            if (!IsActiveDuring(contract, period))
                throw new InvalidOperationException($"Contract {contract.Id} is not active during {period}.");

            var start = DateOnly.FromDateTime(contract.StartDate.Date);
            var end = contract.EndDate.HasValue ? DateOnly.FromDateTime(contract.EndDate.Value.Date) : DateOnly.MaxValue;

            var occupancyStart = start > period.FirstDay ? start : period.FirstDay;
            var occupancyEnd = end < period.LastDay ? end : period.LastDay;

            var occupiedDays = occupancyEnd.DayNumber - occupancyStart.DayNumber + 1;
            var isFullMonth = occupiedDays == period.DaysInMonth;

            var amounts = RentHistory.GetAmounts(contract, period);
            var rent = isFullMonth ? amounts.Rent : Prorate(amounts.Rent, occupiedDays, period.DaysInMonth);
            var charges = isFullMonth ? amounts.Charges : Prorate(amounts.Charges, occupiedDays, period.DaysInMonth);

            var isMoveInMonth = RentPeriod.From(start) == period;
            var familyAllowanceFundAmount = isMoveInMonth ? 0 : Math.Min(amounts.FamilyAllowanceFundAmount, rent + charges);

            return new RentDue(occupancyStart, occupancyEnd, rent, charges, familyAllowanceFundAmount);
        }

        public static RentStatus GetStatus(RentPeriod period, bool isPaid, DateOnly today)
        {
            if (isPaid)
                return RentStatus.Paid;

            var dueDate = new DateOnly(period.Year, period.Month, DueDay);
            return today > dueDate ? RentStatus.Late : RentStatus.Pending;
        }

        private static decimal Prorate(decimal amount, int occupiedDays, int daysInMonth)
        {
            return Math.Round(amount * occupiedDays / daysInMonth, 2, MidpointRounding.AwayFromZero);
        }
    }
}
