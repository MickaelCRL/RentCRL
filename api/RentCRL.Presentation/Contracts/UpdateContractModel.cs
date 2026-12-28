namespace RentCRL.Presentation.Contracts
{
    public record UpdateContractModel
    (
        string TenantEmail,
        decimal Rent,
        decimal Charges,
        decimal Deposit,
        decimal FamilyAllowanceFundAmount,
        DateTimeOffset? EndDate,
        string? Note
    )
    { }
}
