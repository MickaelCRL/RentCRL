namespace RentCRL.Presentation.Contracts
{
    public record RentModel
    (
        Guid Id,
        string EffectiveFrom,
        decimal Amount,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        string Reason,
        string Status
    )
    { }
}
