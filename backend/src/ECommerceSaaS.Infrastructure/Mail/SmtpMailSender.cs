using System.Net;
using System.Net.Mail;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Infrastructure.Security;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Mail;

public sealed class SmtpMailSender : IMailSender
{
    private readonly MailOptions _options;
    private readonly ILogger<SmtpMailSender> _logger;

    public SmtpMailSender(MailOptions options, ILogger<SmtpMailSender> logger)
    {
        _options = options;
        _logger = logger;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<bool> SendAsync(MailMessageModel message, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning("No mail account configured - '{Subject}' to {To} was not sent", message.Subject, message.To);
            return false;
        }

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_options.UserName, _options.Password),
        };

        using var mail = new MailMessage(new MailAddress(_options.From, _options.FromName), new MailAddress(message.To))
        {
            Subject = message.Subject,
            Body = message.Body,
        };

        using var content = message.Attachment is null ? null : new MemoryStream(message.Attachment.Content);

        if (message.Attachment is not null)
        {
            mail.Attachments.Add(new Attachment(content!, message.Attachment.FileName, message.Attachment.ContentType));
        }

        try
        {
            await client.SendMailAsync(mail, ct);
            return true;
        }
        catch (Exception error) when (error is SmtpException or InvalidOperationException or FormatException)
        {
            _logger.LogError(error, "Could not send '{Subject}' to {To}", message.Subject, message.To);
            return false;
        }
    }
}
