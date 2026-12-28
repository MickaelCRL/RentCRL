namespace RentCRL.Presentation.Rents
{
    public record RentPaymentModel
    (
        Guid Id,
        Guid ContractId,
        string Period,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        decimal Total,
        decimal TenantAmount,
        DateTimeOffset PaidAt
    )
    { }
}
