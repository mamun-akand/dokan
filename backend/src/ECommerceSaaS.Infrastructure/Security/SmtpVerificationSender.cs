using System.Net;
using System.Net.Mail;
using ECommerceSaaS.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Security;

public sealed class MailOptions
{
    public const string SectionName = "Mail";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string FromName { get; set; } = "Dokan";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);
}

public sealed class SmtpVerificationSender : IVerificationSender
{
    private readonly MailOptions _options;
    private readonly ILogger<SmtpVerificationSender> _logger;

    public SmtpVerificationSender(MailOptions options, ILogger<SmtpVerificationSender> logger)
    {
        _options = options;
        _logger = logger;
    }

    public async Task<bool> SendAsync(string channel, string target, string code, CancellationToken ct)
    {
        if (channel != "email")
        {
            _logger.LogWarning("No {Channel} provider configured - verification code for {Target} is {Code}", channel, target, code);
            return false;
        }

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_options.UserName, _options.Password),
        };

        using var message = new MailMessage(new MailAddress(_options.From, _options.FromName), new MailAddress(target))
        {
            Subject = $"{code} is your code",
            Body = $"Your verification code is {code}. It works for 10 minutes.\n\nআপনার যাচাই কোড {code}। এটি ১০ মিনিট কাজ করবে।",
        };

        try
        {
            await client.SendMailAsync(message, ct);
            return true;
        }
        catch (SmtpException error)
        {
            _logger.LogError(error, "Could not send the verification code to {Target}; the code is {Code}", target, code);
            return false;
        }
    }
}
