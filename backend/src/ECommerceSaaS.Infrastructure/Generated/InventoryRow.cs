using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class InventoryRow
{
    public long RowId { get; set; }

    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int WarehouseId { get; set; }

    public int ItemId { get; set; }

    public int VariantId { get; set; }

    public decimal Quantity { get; set; }

    public decimal Rate { get; set; }

    public decimal Amount { get; set; }

    public short Direction { get; set; }

    public decimal? BalanceAfter { get; set; }

    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
