namespace RentCRL.Domain.RentPayments
{
    // Everything printed on a rent receipt (article 21 of French law no. 89-462)
    public record RentReceipt(
        string OwnerFullName,
        Address OwnerAddress,
        string TenantFullName,
        string PropertyName,
        Address PropertyAddress,
        DateOnly OccupancyStart,
        DateOnly OccupancyEnd,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        DateOnly PaidAt,
        DateOnly IssuedAt
    )
    {
        public decimal Total => Rent + Charges;
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;
    }
}
