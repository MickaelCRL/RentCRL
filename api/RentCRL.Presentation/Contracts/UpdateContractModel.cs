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
        string? Note,
        // First month of the new rent, charges and housing aid ("yyyy-MM"), the current month by default
        string? AmountsApplyFrom = null
    )
    { }
}
