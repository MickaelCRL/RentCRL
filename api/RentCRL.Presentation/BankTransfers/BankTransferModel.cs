namespace RentCRL.Presentation.BankTransfers
{
    public record BankTransferModel
    (
        Guid Id,
        string Source,
        // Null for the family allowance fund
        Guid? ContractId,
        string PropertyName,
        decimal Amount,
        string Reference,
        string SenderName,
        DateTimeOffset ReceivedAt,
        // Months paid by this transfer, empty when it could not be matched
        List<string> Periods,
        // Money above the rents it pays
        decimal UnallocatedAmount,
        bool NeedsReview
    )
    { }
}
