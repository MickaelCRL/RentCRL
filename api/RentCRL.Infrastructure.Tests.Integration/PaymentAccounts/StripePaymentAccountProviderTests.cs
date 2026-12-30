using RentCRL.Domain.PaymentAccounts;
using RentCRL.Infrastructure.PaymentAccounts;
using Serilog;
using Shouldly;
using System.Security.Cryptography;
using System.Text;

namespace RentCRL.Infrastructure.Tests.Integration.PaymentAccounts
{
    // Does not call Stripe: only checks that messages not sent by Stripe are refused
    public class StripePaymentAccountProviderTests
    {
        private const string WebhookSecret = "whsec_test";
        private const string TransactionId = "ccsbtxn_123";

        private StripePaymentAccountProvider _provider;

        [SetUp]
        public void SetUp()
        {
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _provider = new StripePaymentAccountProvider(new StripeSettings { WebhookSecret = WebhookSecret }, silentLogger);
        }

        [Test]
        public void ReadNotification_ValidSignature_ReturnNotification()
        {
            var payload = CreatePayload(TransactionId);

            var result = _provider.ReadNotification(payload, Sign(payload, WebhookSecret, DateTimeOffset.UtcNow));

            result.IsSuccess.ShouldBeTrue();
            result.Value.Type.ShouldBe(PaymentNotificationType.TransferReceived);
            result.Value.TransactionId.ShouldBe(TransactionId);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("invalid")]
        [TestCase("t=1,v1=invalid")]
        public void ReadNotification_InvalidSignature_ReturnFailure(string? signature)
        {
            var result = _provider.ReadNotification(CreatePayload(TransactionId), signature!);

            result.IsSuccess.ShouldBeFalse();
            result.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
        }

        [Test]
        public void ReadNotification_SignedWithAnotherSecret_ReturnFailure()
        {
            var payload = CreatePayload(TransactionId);

            var result = _provider.ReadNotification(payload, Sign(payload, "whsec_other", DateTimeOffset.UtcNow));

            result.IsSuccess.ShouldBeFalse();
            result.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
        }

        [Test]
        public void ReadNotification_ModifiedPayload_ReturnFailure()
        {
            var signature = Sign(CreatePayload(TransactionId), WebhookSecret, DateTimeOffset.UtcNow);

            var result = _provider.ReadNotification(CreatePayload("ccsbtxn_other"), signature);

            result.IsSuccess.ShouldBeFalse();
            result.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
        }

        [Test]
        public void ReadNotification_OldMessageSentAgain_ReturnFailure()
        {
            var payload = CreatePayload(TransactionId);

            var result = _provider.ReadNotification(payload, Sign(payload, WebhookSecret, DateTimeOffset.UtcNow.AddMinutes(-10)));

            result.IsSuccess.ShouldBeFalse();
            result.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
        }

        private static string CreatePayload(string transactionId)
        {
            return $$"""
                {
                  "id": "evt_123",
                  "object": "event",
                  "account": "acct_123",
                  "type": "customer_cash_balance_transaction.created",
                  "data": {
                    "object": {
                      "id": "{{transactionId}}",
                      "object": "customer_cash_balance_transaction",
                      "type": "funded",
                      "currency": "eur",
                      "customer": "cus_123"
                    }
                  }
                }
                """;
        }

        // Same calculation as Stripe
        private static string Sign(string payload, string secret, DateTimeOffset sentAt)
        {
            var timestamp = sentAt.ToUnixTimeSeconds();
            var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
            return $"t={timestamp},v1={Convert.ToHexStringLower(hash)}";
        }
    }
}
