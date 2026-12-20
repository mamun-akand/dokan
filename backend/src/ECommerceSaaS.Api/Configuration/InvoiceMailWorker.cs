using System.Threading.Channels;
using ECommerceSaaS.Application.Interfaces.Services;

namespace ECommerceSaaS.Api.Configuration;

public sealed class InvoiceMailQueue : IInvoiceMailQueue
{
    private readonly Channel<InvoiceMailJob> _jobs = Channel.CreateUnbounded<InvoiceMailJob>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<InvoiceMailJob> Reader => _jobs.Reader;

    public void Enqueue(InvoiceMailJob job) => _jobs.Writer.TryWrite(job);
}

public sealed class InvoiceMailWorker : BackgroundService
{
    private readonly InvoiceMailQueue _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<InvoiceMailWorker> _logger;

    public InvoiceMailWorker(InvoiceMailQueue queue, IServiceScopeFactory scopes, ILogger<InvoiceMailWorker> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IInvoiceService>().EmailAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                _logger.LogError(error, "Invoice email for order {HeaderId} in account {AccountId} failed", job.HeaderId, job.AccountId);
            }
        }
    }
}
