using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>What a scan found, in the order the engine looks.</summary>
public static class ScanStatus
{
    /// <summary>One of our items already carries this barcode.</summary>
    public const string Exists = "exists";

    /// <summary>The reference list knows the pack and some of our barcode-less items look like it.</summary>
    public const string Match = "match";

    /// <summary>The reference list knows the pack, none of ours looks like it: offer a filled-in new item.</summary>
    public const string Reference = "reference";

    /// <summary>Nobody knows it: a new item with only the barcode filled in.</summary>
    public const string Unknown = "unknown";
}

public sealed record ItemScanResponse
{
    public required string Status { get; init; }

    /// <summary>The barcode to save on the item - the standard form when the scan is a real barcode.</summary>
    public required string Barcode { get; init; }

    /// <summary>Set when <see cref="Status"/> is exists.</summary>
    public ScanItem? Item { get; init; }

    /// <summary>What the reference list says the pack is (match and reference).</summary>
    public ScanReference? Reference { get; init; }

    /// <summary>Our items without a barcode that look like the pack, best first (match only).</summary>
    public IReadOnlyList<ScanCandidate> Candidates { get; init; } = [];

    /// <summary>A new item filled in from the reference, for staff to check and edit (match and reference).</summary>
    public ItemDraft? Draft { get; init; }

    /// <summary>Every source side by side: how sure, what disagrees (match and reference).</summary>
    public ProductCheckResponse? Check { get; init; }
}

public sealed record ScanItem
{
    public required int ItemId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Code { get; init; }
    public string? BrandName { get; init; }
    public string? PrimaryImageUrl { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record ScanCandidate
{
    public required ScanItem Item { get; init; }

    /// <summary>0..1, how alike the names are.</summary>
    public required double Score { get; init; }
}

public sealed record ScanReference
{
    public required string Name { get; init; }

    /// <summary>Whose name it is: the reference list, or an open product database when the list has no row.</summary>
    public string Source { get; init; } = ProductSources.Reference;
    public string? Size { get; init; }
    public string? CategoryName { get; init; }
    public string? SubCategoryName { get; init; }
    public string? MinorCategoryName { get; init; }
    public decimal? Mrp { get; init; }

    /// <summary>Other products the same barcode is filed under in the source - shown, never guessed between.</summary>
    public IReadOnlyList<string> OtherNames { get; init; } = [];
}

public sealed record ItemDraft
{
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public int? CategoryId { get; init; }
    public int? BrandId { get; init; }
    public int? UnitId { get; init; }
    public required decimal Mrp { get; init; }
    public required decimal SellingPrice { get; init; }
    public required string Barcode { get; init; }

    /// <summary>A product database's picture of the pack - copied into the shop's picture store when the item
    /// is saved (POST /api/items/check/picture), never before.</summary>
    public string? ImageUrl { get; init; }
}

/// <summary>A row of dbo.ItemReference as the engine needs it.</summary>
public sealed record ReferenceRow
{
    public required string ItemName { get; init; }

    /// <summary>Whose list the row is from (shwapno, ipos-22, ...).</summary>
    public string? Source { get; init; }

    public string? PrintedItemCode { get; init; }
    public string? CategoryName { get; init; }
    public string? SubCategoryName { get; init; }
    public string? MinorCategoryName { get; init; }
    public decimal? Mrp { get; init; }
    public required bool IsActive { get; init; }
    public DateTime? SourceUpdatedAt { get; init; }
    public string? AiNameEn { get; init; }
    public string? AiNameBn { get; init; }
}

public interface IItemScanRepository
{
    /// <summary>Our item carrying any of these barcodes (item or variant), hidden ones too - a hidden item is
    /// still ours and must not be created twice.</summary>
    Task<ScanItem?> FindItemAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct);

    Task<IReadOnlyList<ReferenceRow>> FindReferenceAsync(string barcodeKey, CancellationToken ct);

    Task<IReadOnlyList<ScanItem>> ListItemsWithoutBarcodeAsync(int accountId, CancellationToken ct);

    /// <summary>Our items (and items with a variant) carrying any of these barcodes, except <paramref name="exceptItemId"/>.</summary>
    Task<IReadOnlyList<ScanItem>> ListItemsWithBarcodeAsync(int accountId, IReadOnlyList<string> spellings, int? exceptItemId, CancellationToken ct);

    /// <summary>How other Dokan shops named the pack when they saved it with this barcode - names only, never
    /// which shop, its prices or its pictures.</summary>
    Task<IReadOnlyList<ShopItemName>> ListOtherShopsItemsAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct);
}

public interface IItemScanService
{
    Task<ItemScanResponse> ScanAsync(TenantContext tenant, string code, CancellationToken ct);
}
