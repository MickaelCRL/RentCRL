namespace RentCRL.Presentation.BankTransfers
{
    public record BankTransferModel
    (
        Guid Id,
        string Source,
        string PropertyName,
        decimal Amount,
        string Reference,
        string SenderName,
        DateTimeOffset ReceivedAt,
        // Months paid by this transfer, empty when it could not be matched
        List<string> Periods,
        bool NeedsReview
    )
    { }
}
