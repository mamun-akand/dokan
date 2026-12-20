using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>Where a claim about a barcode came from. Kept as short keys; the app shows the names.</summary>
public static class ProductSources
{
    /// <summary>dbo.ItemReference - another shop's own list (Shwapno first).</summary>
    public const string Reference = "reference";

    /// <summary>Items other Dokan shops have saved with this barcode - staff scanned the pack itself.</summary>
    public const string Shops = "shops";

    public const string OpenFoodFacts = "openfoodfacts";
    public const string OpenBeautyFacts = "openbeautyfacts";
    public const string OpenProductsFacts = "openproductsfacts";
    public const string UpcItemDb = "upcitemdb";

    /// <summary>Sources that copy one another count as one voice when deciding how sure we are.</summary>
    public static string Family(string source) => source switch
    {
        OpenFoodFacts or OpenBeautyFacts or OpenProductsFacts => "openfacts",
        _ => source,
    };
}

/// <summary>What one outside product database said about a barcode - found or not. Cached in
/// dbo.ProductSourceCache so each barcode is asked about once.</summary>
public sealed record SourceProduct
{
    public required string BarcodeKey { get; init; }
    public required string Source { get; init; }
    public required bool Found { get; init; }
    public string? Name { get; init; }

    /// <summary>The language of <see cref="Name"/> ("en", "fr"); null when the source only speaks English.</summary>
    public string? NameLanguage { get; init; }

    public string? Brand { get; init; }

    /// <summary>The pack size as the source writes it: "400 g", "1.5 L".</summary>
    public string? Quantity { get; init; }

    public string? Category { get; init; }
    public string? ImageUrl { get; init; }
    public DateTime FetchedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>One outside product database (free, open). Returns null when it could not answer now
/// (offline, rate limited) - that is not cached, so the next check asks again.</summary>
public interface IProductSource
{
    string Key { get; }

    Task<SourceProduct?> LookupAsync(string barcodeKey, CancellationToken ct);
}

public interface IProductSourceCache
{
    Task<IReadOnlyList<SourceProduct>> GetAsync(string barcodeKey, CancellationToken ct);

    Task SaveAsync(IReadOnlyList<SourceProduct> answers, CancellationToken ct);

    /// <summary>A picture address some source gave us - the only outside pictures we copy.</summary>
    Task<bool> IsKnownImageAsync(string url, CancellationToken ct);
}

/// <summary>Asks the outside databases about a barcode, cache first.</summary>
public interface IProductSourceLookup
{
    /// <param name="askOutside">False: only what is cached (instant). True: ask the sources that have
    /// no fresh answer yet, waiting a few seconds at most.</param>
    Task<IReadOnlyList<SourceProduct>> LookupAsync(string barcodeKey, bool askOutside, CancellationToken ct);
}

/// <summary>Copies a picture an outside source has for a pack into the shop's own picture store.</summary>
public interface IProductImageImporter
{
    Task<string> ImportAsync(int accountId, string url, string? name, CancellationToken ct);
}

/// <summary>An item as staff are about to save it (or as it is saved), to be checked against every source.</summary>
public sealed record ItemCheckRequest
{
    /// <summary>The item being edited; null for a new one. It is not its own duplicate.</summary>
    public int? ItemId { get; init; }

    public string? Barcode { get; init; }
    public string? Name { get; init; }
    public int? BrandId { get; init; }
    public string? ImageUrl { get; init; }
}

/// <summary>How sure the sources together are about what the barcode is.</summary>
public static class CheckConfidence
{
    /// <summary>Two independent sources say the same.</summary>
    public const string High = "high";

    /// <summary>One source, nobody against it.</summary>
    public const string Medium = "medium";

    /// <summary>The sources disagree.</summary>
    public const string Low = "low";

    /// <summary>Nobody knows the barcode.</summary>
    public const string None = "none";
}

/// <summary>What the check found. The app writes the sentence (English or Bengali) from the code.</summary>
public static class CheckCodes
{
    /// <summary>The barcode's last digit does not fit - a typo or a misread.</summary>
    public const string BarcodeInvalid = "barcode-invalid";

    /// <summary>A code the shop printed itself (weighed goods): nobody else knows it.</summary>
    public const string BarcodeStoreOnly = "barcode-store-only";

    /// <summary>Another of our items already carries this barcode.</summary>
    public const string BarcodeDuplicate = "barcode-duplicate";

    /// <summary>No source knows the barcode.</summary>
    public const string Unknown = "unknown";

    /// <summary>The sources name different products.</summary>
    public const string SourcesDisagree = "sources-disagree";

    /// <summary>The reference list says something the other sources do not - it has mistakes now and then.</summary>
    public const string ReferenceDoubtful = "reference-doubtful";

    /// <summary>The sources agree on the product but not on its size.</summary>
    public const string SizeConflict = "size-conflict";

    /// <summary>The item's name is not the product the sources describe.</summary>
    public const string NameMismatch = "name-mismatch";

    /// <summary>Same product, different pack size.</summary>
    public const string SizeMismatch = "size-mismatch";

    /// <summary>The name has no pack size; the sources know it.</summary>
    public const string SizeMissing = "size-missing";

    public const string BrandMissing = "brand-missing";
    public const string BrandMismatch = "brand-mismatch";

    /// <summary>The item has no picture; a source has one.</summary>
    public const string PictureMissing = "picture-missing";

    /// <summary>All good: the item agrees with the sources.</summary>
    public const string Verified = "verified";
}

public static class CheckSeverity
{
    public const string Ok = "ok";
    public const string Info = "info";
    public const string Warn = "warn";
    public const string Error = "error";
}

public sealed record CheckFinding
{
    public required string Code { get; init; }
    public required string Severity { get; init; }

    /// <summary>What the item (or the doubtful source) says now.</summary>
    public string? Value { get; init; }

    /// <summary>What the sources suggest instead - a name, a picture address, a brand name.</summary>
    public string? Suggestion { get; init; }

    /// <summary>The suggested brand, when it is one of the shop's brands (brand-missing, brand-mismatch).</summary>
    public int? BrandId { get; init; }

    /// <summary>How many independent sources agree (verified), or the other names (sources-disagree).</summary>
    public int? Count { get; init; }
}

public sealed record CheckSource
{
    public required string Source { get; init; }
    public required string Name { get; init; }
    public string? Brand { get; init; }
    public string? Size { get; init; }
    public string? ImageUrl { get; init; }

    /// <summary>Says the same as the sources the suggestion is built on.</summary>
    public required bool Agrees { get; init; }
}

public sealed record ProductSuggestion
{
    public required string Name { get; init; }
    public string? Size { get; init; }
    public string? BrandName { get; init; }

    /// <summary>The shop's own brand with that name, if it has one.</summary>
    public int? BrandId { get; init; }

    public string? CategoryName { get; init; }
    public string? ImageUrl { get; init; }
}

public sealed record ProductCheckResponse
{
    /// <summary>The barcode in its standard form; null when it is not a barcode shape.</summary>
    public string? Barcode { get; init; }

    public required bool BarcodeValid { get; init; }

    /// <summary>Where the barcode number was issued (the GS1 office), not always where the pack was made.</summary>
    public string? OriginName { get; init; }

    public string? OriginNameBn { get; init; }

    public required string Confidence { get; init; }

    public ProductSuggestion? Suggested { get; init; }

    public IReadOnlyList<CheckSource> Sources { get; init; } = [];

    public IReadOnlyList<CheckFinding> Findings { get; init; } = [];
}

/// <summary>A pack as another Dokan shop saved it.</summary>
public sealed record ShopItemName(string Name, string? BrandName);

public interface IItemCheckService
{
    Task<ProductCheckResponse> CheckAsync(TenantContext tenant, ItemCheckRequest request, CancellationToken ct);
}
