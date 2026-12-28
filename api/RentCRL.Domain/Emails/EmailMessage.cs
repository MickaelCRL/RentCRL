namespace RentCRL.Domain.Emails
{
    public record EmailMessage(
        string ToEmail,
        string ToName,
        string Subject,
        string HtmlContent,
        IReadOnlyList<EmailAttachment> Attachments = null
    );
}
