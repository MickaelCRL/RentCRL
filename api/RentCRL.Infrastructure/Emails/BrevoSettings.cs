namespace RentCRL.Infrastructure.Emails
{
    public class BrevoSettings
    {
        public string BaseUrl { get; set; } = "https://api.brevo.com/v3/";
        public string ApiKey { get; set; }
        public string SenderEmail { get; set; }
        public string SenderName { get; set; }
    }
}
