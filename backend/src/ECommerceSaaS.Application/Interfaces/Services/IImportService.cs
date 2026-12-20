using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public sealed record SheetRow(int Number, IReadOnlyDictionary<string, string> Cells)
{
    public string? Get(params string[] headers)
    {
        foreach (var header in headers)
        {
            if (Cells.TryGetValue(header.ToLowerInvariant(), out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}

public sealed record SheetData(string Name, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object?>> Rows);

public interface ISpreadsheet
{
    IReadOnlyList<SheetRow> Read(Stream file);

    byte[] Write(IReadOnlyList<SheetData> sheets);
}

public interface IImportService
{
    Task<byte[]> ItemTemplateAsync(TenantContext tenant, CancellationToken ct);

    Task<ImportResult> ImportItemsAsync(TenantContext tenant, Stream file, CancellationToken ct);

    Task<byte[]> PriceTemplateAsync(TenantContext tenant, CancellationToken ct);

    Task<ImportResult> ImportPricesAsync(TenantContext tenant, Stream file, CancellationToken ct);
}
