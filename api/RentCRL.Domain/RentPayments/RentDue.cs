namespace RentCRL.Domain.RentPayments
{
    // Amounts due for one contract over one rental month
    public record RentDue(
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
