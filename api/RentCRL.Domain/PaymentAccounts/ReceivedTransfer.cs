namespace RentCRL.Domain.PaymentAccounts
{
    // Bank transfer received on a virtual IBAN, as reported by the payment provider
    public record ReceivedTransfer(
        string TransactionId,
        string CustomerId,
        decimal Amount,
        string Reference,
        string SenderName,
        string SenderIbanLast4,
        DateTimeOffset ReceivedAt
    );
}
