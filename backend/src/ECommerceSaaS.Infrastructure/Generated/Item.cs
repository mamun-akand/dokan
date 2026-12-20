using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Item
{
    public int ItemId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int CategoryId { get; set; }

    public int BrandId { get; set; }

    public int UnitId { get; set; }

    public string Name { get; set; } = null!;

    public string Code { get; set; } = null!;

    public string? Sku { get; set; }

    public string? Barcode { get; set; }

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal Mrp { get; set; }

    public decimal TaxPercentage { get; set; }

    public bool HasVariant { get; set; }

    public bool IsSellableOnline { get; set; }

    public decimal ReorderLevel { get; set; }

    public string? PrimaryImageUrl { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public string? NameBn { get; set; }

    public string? ShortDescriptionBn { get; set; }

    public string? DescriptionBn { get; set; }
}
