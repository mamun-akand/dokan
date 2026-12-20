namespace ECommerceSaaS.Application.DTOs.Inventory;


public sealed record InventoryLineRequest
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }
    public decimal? Rate { get; init; }
}

public sealed record OpeningStockRequest
{
    public int WarehouseId { get; init; }
    public string? ReferenceNo { get; init; }
    public string? Remarks { get; init; }
    public IReadOnlyList<InventoryLineRequest> Lines { get; init; } = [];
}

public sealed record AdjustmentRequest
{
    public int WarehouseId { get; init; }
    public bool IsIncrease { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public IReadOnlyList<InventoryLineRequest> Lines { get; init; } = [];
}

public sealed record DamageRequest
{
    public int WarehouseId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public IReadOnlyList<InventoryLineRequest> Lines { get; init; } = [];
}

public sealed record TransferRequest
{
    public int FromWarehouseId { get; init; }
    public int ToWarehouseId { get; init; }
    public string? Remarks { get; init; }
    public IReadOnlyList<InventoryLineRequest> Lines { get; init; } = [];
}

public sealed record InventoryFilter
{
    public byte? TransactionType { get; init; }
    public int? WarehouseId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

public sealed record InventoryRowResponse
{
    public long RowId { get; init; }
    public int ItemId { get; init; }
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameBn { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public int VariantId { get; init; }
    public string? VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public decimal Quantity { get; init; }
    public decimal Rate { get; init; }
    public decimal Amount { get; init; }
    public short Direction { get; init; }
    public decimal? BalanceAfter { get; init; }
}

public sealed record InventoryHeaderResponse
{
    public int HeaderId { get; init; }
    public int BranchId { get; init; }
    public int WarehouseId { get; init; }
    public string WarehouseName { get; init; } = string.Empty;
    public string? WarehouseNameBn { get; init; }
    public byte TransactionType { get; init; }
    public string TransactionTypeName { get; init; } = string.Empty;
    public DateTime TransactionDate { get; init; }
    public string? ReferenceNo { get; init; }
    public string? SourceDocumentType { get; init; }
    public int? SourceHeaderId { get; init; }
    public int? CounterHeaderId { get; init; }
    public decimal TotalQuantity { get; init; }
    public decimal TotalAmount { get; init; }
    public string? Reason { get; init; }
    public string? Remarks { get; init; }
    public byte Status { get; init; }
    public DateTime? PostedAt { get; init; }
    public IReadOnlyList<InventoryRowResponse> Rows { get; init; } = [];
}

public sealed record StockResponse
{
    public int BranchId { get; init; }
    public int WarehouseId { get; init; }
    public string WarehouseName { get; init; } = string.Empty;
    public string? WarehouseNameBn { get; init; }
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameBn { get; init; }
    public int VariantId { get; init; }
    public string? VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public string? UnitShortName { get; init; }
    public string? UnitShortNameBn { get; init; }
    public decimal Quantity { get; init; }
    public decimal ReservedQuantity { get; init; }
    public decimal AvailableQuantity { get; init; }
    public decimal ReorderLevel { get; init; }
    public decimal AverageCost { get; init; }
    public DateTime? LastMovementAt { get; init; }
}

public sealed record StockMovementResponse
{
    public long RowId { get; init; }
    public int HeaderId { get; init; }
    public byte TransactionType { get; init; }
    public string TransactionTypeName { get; init; } = string.Empty;
    public DateTime At { get; init; }
    public int WarehouseId { get; init; }
    public string WarehouseName { get; init; } = string.Empty;
    public string? WarehouseNameBn { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }
    public short Direction { get; init; }
    public decimal? BalanceAfter { get; init; }
    public string? ReferenceNo { get; init; }
    public string? Remarks { get; init; }
}


public sealed record SupplierResponse
{
    public int SupplierId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? ContactName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public decimal Balance { get; init; }
    public bool IsActive { get; init; }
}

public sealed record SaveSupplierRequest
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? ContactName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record PurchaseLineRequest
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }
    public decimal Rate { get; init; }
    public decimal DiscountAmount { get; init; }
}

public sealed record CreatePurchaseRequest
{
    public int WarehouseId { get; init; }
    public int SupplierId { get; init; }
    public string? SupplierInvoiceNo { get; init; }
    public DateTime? PurchaseDate { get; init; }
    public string? Remarks { get; init; }
    public bool Post { get; init; } = true;
    public IReadOnlyList<PurchaseLineRequest> Lines { get; init; } = [];
}

public sealed record PurchaseRowResponse
{
    public long RowId { get; init; }
    public int ItemId { get; init; }
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameBn { get; init; }
    public int VariantId { get; init; }
    public string? VariantName { get; init; }
    public decimal Quantity { get; init; }
    public decimal Rate { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed record PurchaseResponse
{
    public int HeaderId { get; init; }
    public string PurchaseNo { get; init; } = string.Empty;
    public DateTime PurchaseDate { get; init; }
    public int BranchId { get; init; }
    public int WarehouseId { get; init; }
    public string WarehouseName { get; init; } = string.Empty;
    public int SupplierId { get; init; }
    public string SupplierName { get; init; } = string.Empty;
    public string? SupplierNameBn { get; init; }
    public string? SupplierInvoiceNo { get; init; }
    public decimal SubTotal { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal PaidAmount { get; init; }
    public byte Status { get; init; }
    public int? InventoryHeaderId { get; init; }
    public DateTime? PostedAt { get; init; }
    public string? Remarks { get; init; }
    public IReadOnlyList<PurchaseRowResponse> Rows { get; init; } = [];
}
