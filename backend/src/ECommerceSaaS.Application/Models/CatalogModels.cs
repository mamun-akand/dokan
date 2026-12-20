namespace ECommerceSaaS.Application.Models;


public sealed record CategoryWrite
{
    public required int ParentCategoryId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public string? ImageUrl { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record BrandWrite
{
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public string? LogoUrl { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record UnitWrite
{
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string ShortName { get; init; }
    public string? ShortNameBn { get; init; }
    public byte DecimalPlaces { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record ItemWrite
{
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Code { get; init; }
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public required int CategoryId { get; init; }
    public required int BrandId { get; init; }
    public required int UnitId { get; init; }
    public string? ShortDescription { get; init; }
    public string? ShortDescriptionBn { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public decimal PurchasePrice { get; init; }
    public decimal SellingPrice { get; init; }
    public decimal Mrp { get; init; }
    public decimal TaxPercentage { get; init; }
    public bool IsSellableOnline { get; init; } = true;
    public decimal ReorderLevel { get; init; }
    public string? PrimaryImageUrl { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record VariantWrite
{
    public required int ItemId { get; init; }
    public required string VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public string? Attribute1Name { get; init; }
    public string? Attribute1Value { get; init; }
    public string? Attribute2Name { get; init; }
    public string? Attribute2Value { get; init; }
    public string? Attribute3Name { get; init; }
    public string? Attribute3Value { get; init; }
    public decimal? SellingPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
}

public sealed record ItemImageWrite
{
    public required int ItemId { get; init; }
    public required int VariantId { get; init; }
    public required string ImageUrl { get; init; }
    public string? AltText { get; init; }
    public int SortOrder { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed record BranchPriceWrite
{
    public required int BranchId { get; init; }
    public required int ItemId { get; init; }
    public required int VariantId { get; init; }
    public required decimal SellingPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
    public DateTime? EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
}


public readonly record struct PriceKey(int ItemId, int VariantId);

public static class PriceSources
{
    public const string BranchOverride = "BranchPrice";
    public const string Variant = "Variant";
    public const string Item = "Item";
}

public sealed record ResolvedPrice(decimal SellingPrice, decimal Mrp, decimal TaxPercentage, string Source);


public sealed record ItemPriceRow(int ItemId, decimal SellingPrice, decimal Mrp, decimal TaxPercentage);

public sealed record VariantPriceRow(int VariantId, int ItemId, decimal? SellingPrice);

public sealed record BranchPriceRow(
    int ItemBranchPriceId,
    int ItemId,
    int VariantId,
    decimal SellingPrice,
    DateTime? EffectiveFrom,
    DateTime? EffectiveTo);

public sealed record PriceHistoryWrite(int BranchId, int ItemId, int VariantId, decimal? OldSellingPrice, decimal NewSellingPrice, decimal? OldMrp, decimal? NewMrp, string Source, decimal? OldPurchasePrice = null, decimal? NewPurchasePrice = null);
