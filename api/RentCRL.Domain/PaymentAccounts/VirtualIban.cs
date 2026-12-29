namespace RentCRL.Domain.PaymentAccounts
{
    // IBAN dedicated to one payer. The money received on it belongs to the owner.
    // CustomerId identifies the payer at the payment provider.
    public record VirtualIban(
        string CustomerId,
        string Iban,
        string Bic,
        string AccountHolderName,
        DateTimeOffset CreatedAt
    );
}
