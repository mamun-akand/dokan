using ECommerceSaaS.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Security;

public sealed class LoggingVerificationSender : IVerificationSender
{
    private readonly ILogger<LoggingVerificationSender> _logger;

    public LoggingVerificationSender(ILogger<LoggingVerificationSender> logger) => _logger = logger;

    public Task<bool> SendAsync(string channel, string target, string code, CancellationToken ct)
    {
        _logger.LogWarning("No {Channel} provider configured - verification code for {Target} is {Code}", channel, target, code);

        return Task.FromResult(false);
    }
}
