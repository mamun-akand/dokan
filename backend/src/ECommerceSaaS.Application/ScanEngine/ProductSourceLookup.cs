using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Asks the free product databases about a barcode - each one at most once in a while, because every
/// answer, "not found" too, is kept in dbo.ProductSourceCache. A slow or failing source never holds a scan
/// up for more than a few seconds and never fails it: it is simply left out and asked again next time.
/// </summary>
public sealed class ProductSourceLookup : IProductSourceLookup
{
    private static readonly TimeSpan FoundFresh = TimeSpan.FromDays(90);
    private static readonly TimeSpan MissingFresh = TimeSpan.FromDays(14);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(4);

    private readonly IReadOnlyList<IProductSource> _sources;
    private readonly IProductSourceCache _cache;
    private readonly ILogger<ProductSourceLookup> _logger;

    public ProductSourceLookup(IEnumerable<IProductSource> sources, IProductSourceCache cache, ILogger<ProductSourceLookup> logger)
    {
        _sources = sources.ToList();
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SourceProduct>> LookupAsync(string barcodeKey, bool askOutside, CancellationToken ct)
    {
        var cached = await _cache.GetAsync(barcodeKey, ct);
        var now = DateTime.UtcNow;

        var due = askOutside
            ? (from s in _sources
               let answer = cached.FirstOrDefault(c => c.Source == s.Key)
               where answer is null || now - answer.FetchedAt > (answer.Found ? FoundFresh : MissingFresh)
               select s).ToList()
            : [];

        if (due.Count == 0)
        {
            return cached.Where(c => c.Found).ToList();
        }

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(Budget);

        var answers = (await Task.WhenAll(due.Select(s => AskAsync(s, barcodeKey, budget.Token))))
            .OfType<SourceProduct>()
            .ToList();

        if (answers.Count > 0)
        {
            await _cache.SaveAsync(answers, ct);
        }

        var fresh = answers.Select(a => a.Source).ToHashSet();

        return cached.Where(c => !fresh.Contains(c.Source)).Concat(answers).Where(c => c.Found).ToList();
    }

    private async Task<SourceProduct?> AskAsync(IProductSource source, string barcodeKey, CancellationToken ct)
    {
        try
        {
            return await source.LookupAsync(barcodeKey, ct);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or OperationCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogInformation("Product source {Source} gave no answer for {Barcode}: {Reason}", source.Key, barcodeKey, error.Message);
            return null;
        }
    }
}
