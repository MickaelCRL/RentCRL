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
        DateOnly IssuedAt,
        // Person signing for the landlord when it is a company
        string OwnerRepresentativeName = null,
        // Registration of the landlord, required on its receipts when it is a company (article R123-237 of the French commercial code)
        string OwnerSiren = null,
        string OwnerTradeRegisterCity = null
    )
    {
        public decimal Total => Rent + Charges;
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;
    }
}
