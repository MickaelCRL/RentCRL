namespace RentCRL.Application.Rents
{
    public record TenantRentPayment(
        Guid RentPaymentId,
        string Period,
        string PropertyName,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        DateTimeOffset PaidAt
    )
    {
        public decimal Total => Rent + Charges;
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;
    }
}
