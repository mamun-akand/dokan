using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class InventoryHeader
{
    public int HeaderId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int WarehouseId { get; set; }

    public byte TransactionType { get; set; }

    public DateTime TransactionDate { get; set; }

    public string? ReferenceNo { get; set; }

    public string? SourceDocumentType { get; set; }

    public int? SourceHeaderId { get; set; }

    public int? CounterHeaderId { get; set; }

    public decimal TotalQuantity { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Reason { get; set; }

    public string? Remarks { get; set; }

    public byte Status { get; set; }

    public DateTime? PostedAt { get; set; }

    public int? PostedBy { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
