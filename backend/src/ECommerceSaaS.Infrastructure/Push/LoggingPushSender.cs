using ECommerceSaaS.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Push;

public sealed class LoggingPushSender : IPushSender
{
    private readonly ILogger<LoggingPushSender> _logger;

    public LoggingPushSender(ILogger<LoggingPushSender> logger) => _logger = logger;

    public bool IsConfigured => false;

    public Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct)
    {
        _logger.LogWarning("No push provider configured - would have sent \"{Title} / {Body}\" to {Count} device(s)", message.Title, message.Body, tokens.Count);

        return Task.FromResult<IReadOnlyList<string>>([]);
    }
}
