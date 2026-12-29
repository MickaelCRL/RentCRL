using RentCRL.Domain.PaymentAccounts;
using RentCRL.Infrastructure.PaymentAccounts;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.PaymentAccounts
{
    // Does not call Stripe: only checks that unsigned messages are refused
    public class StripePaymentAccountProviderTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("invalid")]
        [TestCase("t=1,v1=invalid")]
        public void ReadNotification_InvalidSignature_ReturnFailure(string? signature)
        {
            var silentLogger = new LoggerConfiguration().CreateLogger();
            var provider = new StripePaymentAccountProvider(new StripeSettings { WebhookSecret = "whsec_test" }, silentLogger);

            var result = provider.ReadNotification("{}", signature!);

            result.IsSuccess.ShouldBeFalse();
            result.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
        }
    }
}
