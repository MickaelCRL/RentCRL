namespace RentCRL.Domain.PaymentAccounts
{
    public enum PaymentNotificationType
    {
        // Nothing to do for RentCRL
        Other,
        AccountUpdated,
        TransferReceived
    }

    // Authenticated message sent by the payment provider.
    // CustomerId and TransactionId are only set when a transfer is received.
    public record PaymentNotification(
        PaymentNotificationType Type,
        string PaymentAccountId,
        string CustomerId = null,
        string TransactionId = null
    );
}
