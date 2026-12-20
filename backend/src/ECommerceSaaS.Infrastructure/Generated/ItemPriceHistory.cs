using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class ItemPriceHistory
{
    public long PriceHistoryId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int ItemId { get; set; }

    public int VariantId { get; set; }

    public decimal? OldSellingPrice { get; set; }

    public decimal NewSellingPrice { get; set; }

    public decimal? OldMrp { get; set; }

    public decimal? NewMrp { get; set; }

    public string Source { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public int ChangedBy { get; set; }

    public decimal? OldPurchasePrice { get; set; }

    public decimal? NewPurchasePrice { get; set; }
}
