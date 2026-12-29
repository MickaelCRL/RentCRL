using RentCRL.Domain.Results;

namespace RentCRL.Domain.PaymentAccounts
{
    public class PaymentAccountErrors
    {
        public static readonly Error PaymentProviderUnavailable = new("PaymentProviderUnavailable", "The payment provider could not process the request.");
        public static readonly Error InvalidNotification = new("InvalidPaymentNotification", "The payment notification is not signed by the provider.");
    }
}
