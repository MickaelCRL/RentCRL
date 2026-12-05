using RentCRL.Domain.Results;

namespace RentCRL.Domain.Emails
{
    public class EmailErrors
    {
        public static readonly Error CouldNotSendEmail = new("CouldNotSendEmail", "Could not send email");
    }
}
