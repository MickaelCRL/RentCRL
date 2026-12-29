using RentCRL.Domain.Contracts;

namespace RentCRL.Domain.RentPayments
{
    // A new rent only applies from a given month: the months before keep the amounts agreed at the time
    public static class RentHistory
    {
        public static RentAmounts GetAmounts(Contract contract, RentPeriod period)
        {
            // "yyyy-MM" sorts in chronological order
            var previous = contract.PreviousRents
                .OrderBy(p => p.UntilPeriod, StringComparer.Ordinal)
                .FirstOrDefault(p => string.CompareOrdinal(period.ToString(), p.UntilPeriod) <= 0);

            return previous != null
                ? new RentAmounts(previous.Rent, previous.Charges, previous.FamilyAllowanceFundAmount)
                : new RentAmounts(contract.Rent, contract.Charges, contract.FamilyAllowanceFundAmount);
        }

        // Month from which the amounts of the contract apply, null when they never changed
        public static RentPeriod GetLastChange(Contract contract)
        {
            var lastUntilPeriod = contract.PreviousRents.Max(p => p.UntilPeriod);
            return RentPeriod.TryParse(lastUntilPeriod, out var period) ? period.Next() : null;
        }

        // History to store when new amounts apply from the given month. Changes planned after this month are replaced.
        public static List<PreviousRent> Revise(Contract contract, RentPeriod applyFrom)
        {
            var history = contract.PreviousRents
                .Where(p => string.CompareOrdinal(p.UntilPeriod, applyFrom.ToString()) < 0)
                .ToList();

            var start = RentPeriod.From(DateOnly.FromDateTime(contract.StartDate.Date));
            if (applyFrom.FirstDay <= start.FirstDay)
                return history;

            var lastUnchanged = applyFrom.Previous();
            if (history.All(p => p.UntilPeriod != lastUnchanged.ToString()))
            {
                var amounts = GetAmounts(contract, lastUnchanged);
                history.Add(new PreviousRent(lastUnchanged.ToString(), amounts.Rent, amounts.Charges, amounts.FamilyAllowanceFundAmount));
            }

            return history;
        }

        // The amounts stay the same but apply from another month: the owner planned the change too early or too late
        public static List<PreviousRent> MoveLastChange(Contract contract, RentPeriod applyFrom)
        {
            var lastChange = GetLastChange(contract);
            if (lastChange == null)
                return contract.PreviousRents;

            if (applyFrom.FirstDay <= lastChange.FirstDay)
                return Revise(contract, applyFrom);

            var history = contract.PreviousRents.OrderBy(p => p.UntilPeriod, StringComparer.Ordinal).ToList();
            history[^1] = history[^1] with { UntilPeriod = applyFrom.Previous().ToString() };
            return history;
        }
    }
}
