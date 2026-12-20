using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class ItemVariant
{
    public int VariantId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int ItemId { get; set; }

    public string VariantName { get; set; } = null!;

    public string? Sku { get; set; }

    public string? Barcode { get; set; }

    public string? Attribute1Name { get; set; }

    public string? Attribute1Value { get; set; }

    public string? Attribute2Name { get; set; }

    public string? Attribute2Value { get; set; }

    public string? Attribute3Name { get; set; }

    public string? Attribute3Value { get; set; }

    public decimal? SellingPrice { get; set; }

    public decimal? PurchasePrice { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public string? VariantNameBn { get; set; }
}
