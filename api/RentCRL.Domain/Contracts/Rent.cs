using RentCRL.Domain.RentPayments;

namespace RentCRL.Domain.Contracts
{
    // Monthly amounts of a lease from a given month, until the next rent applies. A change adds a rent, the old one stays as history.
    public record Rent
    {
        public Guid Id { get; }
        public RentPeriod EffectiveFrom { get; }
        // Monthly rent excluding charges
        public decimal Amount { get; }
        // Monthly advance payment for service charges, adjusted yearly against actual costs
        public decimal Charges { get; }
        public decimal FamilyAllowanceFundAmount { get; }
        public RentChangeReason Reason { get; }

        public Rent(Guid id, RentPeriod effectiveFrom, decimal amount, decimal charges, decimal familyAllowanceFundAmount, RentChangeReason reason)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Id cannot be empty.", nameof(id));

            if (amount <= 0)
                throw new ArgumentException("Amount must be greater than zero.", nameof(amount));

            if (charges < 0)
                throw new ArgumentException("Charges cannot be negative.", nameof(charges));

            if (familyAllowanceFundAmount < 0)
                throw new ArgumentException("FamilyAllowanceFundAmount cannot be negative.", nameof(familyAllowanceFundAmount));

            Id = id;
            EffectiveFrom = effectiveFrom ?? throw new ArgumentNullException(nameof(effectiveFrom));
            Amount = amount;
            Charges = charges;
            FamilyAllowanceFundAmount = familyAllowanceFundAmount;
            Reason = reason;
        }

        public bool HasSameAmounts(decimal amount, decimal charges, decimal familyAllowanceFundAmount)
        {
            return Amount == amount && Charges == charges && FamilyAllowanceFundAmount == familyAllowanceFundAmount;
        }
    }
}
