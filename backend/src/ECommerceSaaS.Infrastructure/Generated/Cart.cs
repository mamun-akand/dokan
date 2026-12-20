using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Cart
{
    public int CartId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int CustomerId { get; set; }

    public int WarehouseId { get; set; }

    public byte Status { get; set; }

    public string? CouponCode { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
