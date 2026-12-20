using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Repositories;

/// <summary>
/// dbo.ProductSourceCache. The cache is a help, never a need: a database without the table yet (migration
/// 015 not run) reads as empty and keeps nothing, and the check simply asks the sources each time.
/// </summary>
public sealed class ProductSourceCacheRepository : IProductSourceCache
{
    private const int MissingTable = 208;

    private readonly AppDbContext _db;
    private readonly ILogger<ProductSourceCacheRepository> _logger;

    public ProductSourceCacheRepository(AppDbContext db, ILogger<ProductSourceCacheRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SourceProduct>> GetAsync(string barcodeKey, CancellationToken ct)
    {
        try
        {
            var query =
                from c in _db.ProductSourceCaches.AsNoTracking()
                where c.BarcodeKey == barcodeKey
                select new SourceProduct
                {
                    BarcodeKey = c.BarcodeKey,
                    Source = c.Source,
                    Found = c.Found,
                    Name = c.Name,
                    NameLanguage = c.NameLanguage,
                    Brand = c.Brand,
                    Quantity = c.Quantity,
                    Category = c.Category,
                    ImageUrl = c.ImageUrl,
                    FetchedAt = c.FetchedAt,
                };

            return await query.ToListAsync(ct);
        }
        catch (SqlException error) when (error.Number == MissingTable)
        {
            return [];
        }
    }

    public async Task SaveAsync(IReadOnlyList<SourceProduct> answers, CancellationToken ct)
    {
        try
        {
            var key = answers[0].BarcodeKey;
            var sources = answers.Select(a => a.Source).ToList();
            var existing = await (from c in _db.ProductSourceCaches
                                  where c.BarcodeKey == key && sources.Contains(c.Source)
                                  select c).ToListAsync(ct);

            foreach (var answer in answers)
            {
                var row = existing.FirstOrDefault(c => c.Source == answer.Source);
                if (row is null)
                {
                    row = new ProductSourceCache { BarcodeKey = answer.BarcodeKey, Source = answer.Source };
                    _db.ProductSourceCaches.Add(row);
                }

                row.Found = answer.Found;
                row.Name = Cut(answer.Name, 300);
                row.NameLanguage = Cut(answer.NameLanguage, 10);
                row.Brand = Cut(answer.Brand, 150);
                row.Quantity = Cut(answer.Quantity, 60);
                row.Category = Cut(answer.Category, 200);
                row.ImageUrl = answer.ImageUrl is { Length: <= 600 } ? answer.ImageUrl : null;
                row.FetchedAt = answer.FetchedAt;
            }

            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException error)
        {
            // Two checks of the same new barcode at once: the other one kept it. Nothing lost.
            _logger.LogInformation("Product source answers not cached: {Reason}", error.InnerException?.Message ?? error.Message);
            _db.ChangeTracker.Clear();
        }
        catch (SqlException error) when (error.Number == MissingTable)
        {
            _db.ChangeTracker.Clear();
        }
    }

    public async Task<bool> IsKnownImageAsync(string url, CancellationToken ct)
    {
        try
        {
            return await _db.ProductSourceCaches.AsNoTracking().AnyAsync(c => c.ImageUrl == url, ct);
        }
        catch (SqlException error) when (error.Number == MissingTable)
        {
            return false;
        }
    }

    private static string? Cut(string? text, int length)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length <= length ? trimmed : trimmed[..length];
    }
}
