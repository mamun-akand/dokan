namespace ECommerceSaaS.Application.DTOs.Catalog;

public sealed record ItemListResponse
{
    public required int ItemId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Code { get; init; }
    public string? Sku { get; init; }
    public required int CategoryId { get; init; }
    public string? CategoryName { get; init; }
    public string? CategoryNameBn { get; init; }
    public string? BrandName { get; init; }
    public string? BrandNameBn { get; init; }
    public string? UnitShortName { get; init; }
    public string? UnitShortNameBn { get; init; }
    public string? ShortDescription { get; init; }
    public string? ShortDescriptionBn { get; init; }
    public string? PrimaryImageUrl { get; init; }
    public required decimal Price { get; init; }
    public required decimal Mrp { get; init; }
    public required bool HasVariant { get; init; }
    public required bool IsSellableOnline { get; init; }
    public required bool IsActive { get; init; }

    /// <summary>Staff lists: the item (or a variant) carries a barcode. Always false for shoppers.</summary>
    public bool HasBarcode { get; init; }
}

public sealed record ItemDetailResponse
{
    public required ItemListResponse Item { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public required decimal TaxPercentage { get; init; }
    public required decimal ReorderLevel { get; init; }
    public int BrandId { get; init; }
    public int UnitId { get; init; }
    public string? Barcode { get; init; }
    public decimal PurchasePrice { get; init; }
    public decimal CatalogPrice { get; init; }
    public required string PriceSource { get; init; }
    public required IReadOnlyList<ItemVariantResponse> Variants { get; init; }
    public required IReadOnlyList<ItemImageResponse> Images { get; init; }
}

public sealed record ItemVariantResponse
{
    public required int VariantId { get; init; }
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
    public required decimal Price { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record ItemImageResponse
{
    public required int ItemImageId { get; init; }
    public required int VariantId { get; init; }
    public required string ImageUrl { get; init; }
    public string? AltText { get; init; }
    public required int SortOrder { get; init; }
    public required bool IsPrimary { get; init; }
}


public sealed record CreateItemRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public int CategoryId { get; init; }
    public int BrandId { get; init; }
    public int UnitId { get; init; }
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
}

public sealed record UpdateItemRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public int CategoryId { get; init; }
    public int BrandId { get; init; }
    public int UnitId { get; init; }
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

public sealed record SetItemActiveRequest
{
    public required bool IsActive { get; init; }
}

public sealed record SetItemBarcodeRequest
{
    public string? Barcode { get; init; }
}

public sealed record CreateVariantRequest
{
    public string VariantName { get; init; } = string.Empty;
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

public sealed record AddItemImageRequest
{
    public int VariantId { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string? AltText { get; init; }
    public int SortOrder { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed record SetBranchPriceRequest
{
    public int VariantId { get; init; }
    public decimal SellingPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
    public DateTime? EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
}

public sealed record BranchPriceResponse
{
    public required int ItemBranchPriceId { get; init; }
    public required int BranchId { get; init; }
    public required int ItemId { get; init; }
    public required int VariantId { get; init; }
    public required decimal SellingPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
    public DateTime? EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record ItemFilter
{
    public int? CategoryId { get; init; }
    public int? BrandId { get; init; }
    public IReadOnlyList<int>? CategoryIds { get; init; }
    public IReadOnlyList<int>? BrandIds { get; init; }
    public bool? SellableOnlineOnly { get; init; }

    /// <summary>Only the items the shop has switched on, or only those it has switched off.</summary>
    public bool? IsActive { get; init; }

    /// <summary>Staff: only items carrying a barcode (on the item or a variant), or only those still without one.</summary>
    public bool? HasBarcode { get; init; }

    /// <summary>Only items selling below their MRP, at the price this branch charges (a branch price wins).</summary>
    public bool? OnSale { get; init; }

    /// <summary>The branch whose price counts for <see cref="OnSale"/>; set by the service, not the caller.</summary>
    public int BranchId { get; init; }
}
