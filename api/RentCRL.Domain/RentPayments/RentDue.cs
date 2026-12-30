namespace RentCRL.Domain.RentPayments
{
    // Amounts due for one contract over one rental month
    public record RentDue(
        // Rent of the contract that applies this month
        Guid RentId,
        DateOnly OccupancyStart,
        DateOnly OccupancyEnd,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount
    )
    {
        public decimal Total => Rent + Charges;
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;
    }
}
