namespace RentCRL.Presentation.Rents
{
    // FamilyAllowanceFundAmount: housing aid actually received for the month, defaults to the contract amount
    public record RecordRentPaymentModel
    (
        string Period,
        DateTimeOffset PaidAt,
        decimal? FamilyAllowanceFundAmount
    )
    { }
}
