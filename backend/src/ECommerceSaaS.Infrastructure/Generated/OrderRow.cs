using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class OrderRow
{
    public long RowId { get; set; }

    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int WarehouseId { get; set; }

    public int ItemId { get; set; }

    public int VariantId { get; set; }

    public string ItemName { get; set; } = null!;

    public string? ItemNameBn { get; set; }

    public string? VariantName { get; set; }

    public string? VariantNameBn { get; set; }

    public string? ImageUrl { get; set; }

    public decimal Quantity { get; set; }

    public decimal Rate { get; set; }

    public decimal Mrp { get; set; }

    public decimal LineAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public int? PromotionId { get; set; }

    public decimal TaxPercentage { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal LineTotal { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
