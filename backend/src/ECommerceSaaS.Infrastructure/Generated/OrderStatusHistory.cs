using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class OrderStatusHistory
{
    public long HistoryId { get; set; }

    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public byte FromStatus { get; set; }

    public byte ToStatus { get; set; }

    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
