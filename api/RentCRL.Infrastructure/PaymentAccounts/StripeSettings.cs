namespace RentCRL.Infrastructure.PaymentAccounts
{
    public class StripeSettings
    {
        public string SecretKey { get; set; }
        // Signs the notifications sent by Stripe
        public string WebhookSecret { get; set; }
    }
}
