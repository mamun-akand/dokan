using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Delivery
{
    public int DeliveryId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int OrderHeaderId { get; set; }

    public int CustomerId { get; set; }

    public byte Status { get; set; }

    public string? CourierName { get; set; }

    public string? RiderName { get; set; }

    public string? RiderPhone { get; set; }

    public string? TrackingNo { get; set; }

    public DateTime? ExpectedAt { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
