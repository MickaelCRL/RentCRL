using RentCRL.Domain.Emails;
using RentCRL.Domain.Results;
using Serilog;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RentCRL.Infrastructure.Emails
{
    public class BrevoEmailService : IEmailService
    {
        private const string SendEmailPath = "smtp/email";

        private readonly HttpClient _httpClient;
        private readonly BrevoSettings _brevoSettings;
        private readonly ILogger _logger;

        public BrevoEmailService(HttpClient httpClient, BrevoSettings brevoSettings, ILogger logger)
        {
            _httpClient = httpClient;
            _brevoSettings = brevoSettings;
            _logger = logger;

            _httpClient.BaseAddress = new Uri(_brevoSettings.BaseUrl);
            _httpClient.DefaultRequestHeaders.Add("api-key", _brevoSettings.ApiKey);
            _httpClient.DefaultRequestHeaders.Add("accept", "application/json");
        }

        public async Task<Result> SendEmailAsync(EmailMessage message)
        {
            if (string.IsNullOrWhiteSpace(_brevoSettings.ApiKey))
            {
                _logger.Error("Brevo ApiKey is not configured. Email to {Recipient} not sent.", message.ToEmail);
                return Result.Failure(EmailErrors.CouldNotSendEmail);
            }

            var request = new BrevoSendEmailRequest(
                new BrevoContact(_brevoSettings.SenderEmail, _brevoSettings.SenderName),
                [new BrevoContact(message.ToEmail, message.ToName)],
                message.Subject,
                message.HtmlContent,
                message.Attachments?
                    .Select(a => new BrevoAttachment(a.Name, Convert.ToBase64String(a.Content)))
                    .ToArray()
            );

            try
            {
                var response = await _httpClient.PostAsJsonAsync(SendEmailPath, request);

                if (response.IsSuccessStatusCode)
                    return Result.Success();

                var body = await response.Content.ReadAsStringAsync();
                _logger.Error("Brevo returned {StatusCode} when sending email to {Recipient}: {Body}",
                    (int)response.StatusCode, message.ToEmail, body);
            }
            catch (HttpRequestException ex)
            {
                _logger.Error(ex, "Brevo request failed when sending email to {Recipient}", message.ToEmail);
            }

            return Result.Failure(EmailErrors.CouldNotSendEmail);
        }

        private record BrevoContact(
            [property: JsonPropertyName("email")] string Email,
            [property: JsonPropertyName("name")] string Name
        );

        private record BrevoAttachment(
            [property: JsonPropertyName("name")] string Name,
            [property: JsonPropertyName("content")] string Content
        );

        private record BrevoSendEmailRequest(
            [property: JsonPropertyName("sender")] BrevoContact Sender,
            [property: JsonPropertyName("to")] BrevoContact[] To,
            [property: JsonPropertyName("subject")] string Subject,
            [property: JsonPropertyName("htmlContent")] string HtmlContent,
            [property: JsonPropertyName("attachment"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] BrevoAttachment[] Attachment
        );
    }
}
