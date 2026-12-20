using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class CouponUsage
{
    public long UsageId { get; set; }

    public int CouponId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int CustomerId { get; set; }

    public int OrderHeaderId { get; set; }

    public decimal DiscountAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
