using RentCRL.Domain.Results;

namespace RentCRL.Domain.Emails
{
    public interface IEmailService
    {
        Task<Result> SendEmailAsync(EmailMessage message);
    }
}
