using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class ItemBranchPrice
{
    public int ItemBranchPriceId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int ItemId { get; set; }

    public int VariantId { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal? PurchasePrice { get; set; }

    public DateTime? EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
