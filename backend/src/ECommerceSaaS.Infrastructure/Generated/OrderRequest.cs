using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class OrderRequest
{
    public int RequestId { get; set; }

    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string Name { get; set; } = null!;

    public decimal Quantity { get; set; }

    public byte Status { get; set; }

    public int? ItemId { get; set; }

    public decimal? AddedQuantity { get; set; }

    public decimal? Rate { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public int? ResolvedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
