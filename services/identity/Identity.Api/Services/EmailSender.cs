using System.Net;
using System.Net.Mail;

namespace Identity.Api.Services;

// Sends emails, in one of two ways:
// - "Smtp:Host" is set -> send a real email (e.g. Gmail, see the README)
// - Not set -> only print the email in the terminal (for local testing, free)
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}

public class SmtpSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";     // Stored with user-secrets, never in a file
    public string From { get; set; } = "";
    public string FromName { get; set; } = "TreeO";
}

public class SmtpEmailSender(SmtpSettings settings) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body)
    {
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(settings.User, settings.Password),
        };
        var from = string.IsNullOrWhiteSpace(settings.From) ? settings.User : settings.From;
        using var message = new MailMessage(new MailAddress(from, settings.FromName), new MailAddress(to))
        {
            Subject = subject,
            Body = body,
        };
        await client.SendMailAsync(message);
    }
}

public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body)
    {
        logger.LogWarning("===== EMAIL (Smtp is not configured, so it is only printed here) =====\nTo: {To}\nSubject: {Subject}\n{Body}\n=====", to, subject, body);
        return Task.CompletedTask;
    }
}
