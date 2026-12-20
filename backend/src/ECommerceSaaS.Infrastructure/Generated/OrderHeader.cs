using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class OrderHeader
{
    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int WarehouseId { get; set; }

    public int CustomerId { get; set; }

    public string OrderNo { get; set; } = null!;

    public DateTime OrderDate { get; set; }

    public byte Status { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public int? CouponId { get; set; }

    public string? CouponCode { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal DeliveryCharge { get; set; }

    public decimal TotalAmount { get; set; }

    public byte PaymentMethod { get; set; }

    public byte PaymentStatus { get; set; }

    public string ShippingName { get; set; } = null!;

    public string ShippingPhone { get; set; } = null!;

    public string ShippingAddressLine1 { get; set; } = null!;

    public string? ShippingAddressLine2 { get; set; }

    public string? ShippingArea { get; set; }

    public string ShippingCity { get; set; } = null!;

    public string? ShippingPostalCode { get; set; }

    public string? Notes { get; set; }

    /// <summary>1 the app, 2 the counter (a sale staff rang up).</summary>
    public byte Channel { get; set; }

    public int? InventoryHeaderId { get; set; }

    public int? ReturnInventoryHeaderId { get; set; }

    public DateTime? CancelledAt { get; set; }

    public string? CancelReason { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
