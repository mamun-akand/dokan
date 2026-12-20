using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class PurchaseHeader
{
    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int WarehouseId { get; set; }

    public int SupplierId { get; set; }

    public string PurchaseNo { get; set; } = null!;

    public DateTime PurchaseDate { get; set; }

    public string? SupplierInvoiceNo { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public byte PaymentStatus { get; set; }

    public byte Status { get; set; }

    public int? InventoryHeaderId { get; set; }

    public DateTime? PostedAt { get; set; }

    public int? PostedBy { get; set; }

    public string? Remarks { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
