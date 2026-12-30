using RentCRL.Domain.Contracts;

namespace RentCRL.Domain.RentPayments
{
    // A new rent only applies from a given month: the months before keep the amounts agreed at the time
    public static class RentHistory
    {
        public static Rent GetRent(Contract contract, RentPeriod period)
        {
            return contract.Rents.LastOrDefault(r => r.EffectiveFrom <= period) ?? contract.Rents[0];
        }

        public static RentValidityStatus GetValidityStatus(Contract contract, Rent rent, RentPeriod current)
        {
            if (rent.EffectiveFrom > current)
                return RentValidityStatus.Upcoming;

            return GetRent(contract, current) == rent ? RentValidityStatus.Current : RentValidityStatus.Past;
        }

        // Month from which the last amounts of the contract apply, null when they never changed
        public static RentPeriod GetLastChange(Contract contract)
        {
            return contract.Rents.Count > 1 ? contract.Rents[^1].EffectiveFrom : null;
        }

        // Rents to store when new amounts apply from the given month. Changes planned after this month are replaced.
        public static List<Rent> Revise(Contract contract, RentPeriod applyFrom, Guid newRentId, decimal amount, decimal charges, decimal familyAllowanceFundAmount)
        {
            var effectiveFrom = LimitToStart(contract, applyFrom);
            var rents = contract.Rents.Where(r => r.EffectiveFrom < effectiveFrom).ToList();
            var replaced = contract.Rents.FirstOrDefault(r => r.EffectiveFrom == effectiveFrom);

            // Back to the amounts of the month before: the change is cancelled
            if (rents.Count > 0 && rents[^1].HasSameAmounts(amount, charges, familyAllowanceFundAmount))
                return rents;

            var reason = RentChangeReason.Correction;
            if (replaced == null)
                reason = rents[^1].Amount == amount && rents[^1].Charges == charges ? RentChangeReason.HousingAidChange : RentChangeReason.Revision;

            rents.Add(new Rent(replaced?.Id ?? newRentId, effectiveFrom, amount, charges, familyAllowanceFundAmount, reason));
            return rents;
        }

        // The amounts stay the same but apply from another month: the owner planned the change too early or too late
        public static List<Rent> MoveLastChange(Contract contract, RentPeriod applyFrom)
        {
            var rents = contract.Rents.ToList();
            if (rents.Count == 1)
                return rents;

            var last = rents[^1];
            var effectiveFrom = LimitToStart(contract, applyFrom);

            rents = rents.SkipLast(1).Where(r => r.EffectiveFrom < effectiveFrom).ToList();
            rents.Add(new Rent(last.Id, effectiveFrom, last.Amount, last.Charges, last.FamilyAllowanceFundAmount, last.Reason));
            return rents;
        }

        private static RentPeriod LimitToStart(Contract contract, RentPeriod period)
        {
            var start = RentPeriod.From(contract.StartDate);
            return period < start ? start : period;
        }
    }
}
