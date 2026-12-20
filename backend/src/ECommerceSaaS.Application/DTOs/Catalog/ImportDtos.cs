namespace ECommerceSaaS.Application.DTOs.Catalog;

public sealed record ImportResult
{
    public int Created { get; init; }
    public int Updated { get; init; }
    public int Unchanged { get; init; }
    public int Failed { get; init; }
    public int StockLines { get; init; }
    public IReadOnlyList<ImportError> Errors { get; init; } = [];
}

public sealed record ImportError(int Row, string Message);

public sealed record PriceHistoryResponse
{
    public required long PriceHistoryId { get; init; }
    public required int BranchId { get; init; }
    public required int VariantId { get; init; }
    public decimal? OldSellingPrice { get; init; }
    public required decimal NewSellingPrice { get; init; }
    public decimal? OldMrp { get; init; }
    public decimal? NewMrp { get; init; }
    public decimal? OldPurchasePrice { get; init; }
    public decimal? NewPurchasePrice { get; init; }
    public required string Source { get; init; }
    public required DateTime ChangedAt { get; init; }
    public required int ChangedBy { get; init; }
}
