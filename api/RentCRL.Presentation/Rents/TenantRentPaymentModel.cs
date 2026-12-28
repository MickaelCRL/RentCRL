namespace RentCRL.Presentation.Rents
{
    public record TenantRentPaymentModel
    (
        Guid RentPaymentId,
        string Period,
        string PropertyName,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        decimal Total,
        decimal TenantAmount,
        DateTimeOffset PaidAt
    )
    { }
}
