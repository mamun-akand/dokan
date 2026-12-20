namespace ECommerceSaaS.Application.Models;


public readonly record struct StockKey(int WarehouseId, int ItemId, int VariantId);

public sealed record StockLevel(int WarehouseId, int ItemId, int VariantId, decimal Quantity, decimal Reserved)
{
    public decimal Available => Quantity - Reserved;
}

public sealed record InventoryLine(int ItemId, int VariantId, decimal Quantity, decimal Rate);

public sealed record InventoryHeaderWrite
{
    public required int BranchId { get; init; }
    public required int WarehouseId { get; init; }
    public required byte TransactionType { get; init; }
    public DateTime? TransactionDate { get; init; }
    public string? ReferenceNo { get; init; }
    public string? SourceDocumentType { get; init; }
    public int? SourceHeaderId { get; init; }
    public string? Reason { get; init; }
    public string? Remarks { get; init; }
}

public sealed record PostedInventory(int HeaderId, IReadOnlyList<PostedInventoryLine> Lines);

public sealed record PostedInventoryLine(int ItemId, int VariantId, decimal Quantity, decimal BalanceAfter);

public sealed record SellableItem(
    int ItemId,
    int VariantId,
    string Name,
    string? NameBn,
    string? VariantName,
    string? VariantNameBn,
    string? ImageUrl,
    string? UnitShortName,
    string? UnitShortNameBn,
    decimal TaxPercentage,
    bool IsActive,
    bool IsSellableOnline);

public sealed record ActivePromotion(int PromotionId, int BranchId, string Name, string? NameBn, byte DiscountType, decimal DiscountValue, int ItemId);

public sealed record CartLine(int CartItemId, int ItemId, int VariantId, decimal Quantity, decimal AddedRate);

public sealed record CartHeader(int CartId, int CustomerId, int BranchId, int WarehouseId, string? CouponCode);

public sealed record DeliveryTerms(decimal DeliveryCharge, decimal? FreeDeliveryAbove);

public sealed record CouponRow(
    int CouponId, int BranchId, string Code, string Name, string? NameBn, byte DiscountType, decimal DiscountValue,
    decimal? MaxDiscountAmount, decimal MinOrderAmount, int? UsageLimit, int? PerCustomerLimit, int UsedCount,
    DateTime? StartsAt, DateTime? EndsAt, bool IsActive);

public sealed record OrderHeaderWrite
{
    public required int BranchId { get; init; }
    public required int WarehouseId { get; init; }
    public required int CustomerId { get; init; }
    public required string OrderNo { get; init; }
    public required byte Status { get; init; }
    public required decimal SubTotal { get; init; }
    public required decimal DiscountAmount { get; init; }
    public int? CouponId { get; init; }
    public string? CouponCode { get; init; }
    public required decimal TaxAmount { get; init; }
    public required decimal DeliveryCharge { get; init; }
    public required decimal TotalAmount { get; init; }
    public required byte PaymentMethod { get; init; }
    public required string ShippingName { get; init; }
    public required string ShippingPhone { get; init; }
    public required string ShippingAddressLine1 { get; init; }
    public string? ShippingAddressLine2 { get; init; }
    public string? ShippingArea { get; init; }
    public required string ShippingCity { get; init; }
    public string? ShippingPostalCode { get; init; }
    public string? Notes { get; init; }

    /// <summary>1 the app, 2 the counter.</summary>
    public byte Channel { get; init; } = ECommerceSaaS.Shared.Constants.OrderChannel.App;
}

public sealed record OrderRequestState(int RequestId, int HeaderId, string Name, decimal Quantity, byte Status);

public sealed record OrderRowWrite
{
    public required int ItemId { get; init; }
    public required int VariantId { get; init; }
    public required string ItemName { get; init; }
    public string? ItemNameBn { get; init; }
    public string? VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public string? ImageUrl { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal Rate { get; init; }
    public required decimal Mrp { get; init; }
    public required decimal LineAmount { get; init; }
    public required decimal DiscountAmount { get; init; }
    public int? PromotionId { get; init; }
    public required decimal TaxPercentage { get; init; }
    public required decimal TaxAmount { get; init; }
    public required decimal LineTotal { get; init; }
}

/// <summary>[DiscountAmount] is the whole-bill discount (a coupon online, the till's discount at the counter).</summary>
public sealed record OrderState(int HeaderId, int BranchId, int WarehouseId, int CustomerId, string OrderNo, byte Status, byte PaymentMethod, byte PaymentStatus, decimal TotalAmount, int? InventoryHeaderId, int? CouponId, byte Channel = ECommerceSaaS.Shared.Constants.OrderChannel.App, decimal DiscountAmount = 0);

public sealed record OrderLineState(int ItemId, int VariantId, decimal Quantity, decimal Rate);

public sealed record PaymentWrite(int BranchId, int OrderHeaderId, int CustomerId, byte Method, string Provider, decimal Amount, string? ProviderReference);

public sealed record PaymentState(int PaymentId, int AccountId, int BranchId, int OrderHeaderId, int CustomerId, byte Method, string Provider, decimal Amount, decimal PaidAmount, byte Status, string? ProviderReference);

public sealed record PaymentTransactionWrite(int PaymentId, int AccountId, int BranchId, byte Type, decimal Amount, byte Status, string Provider, string ProviderTransactionId, string? Payload);

public sealed record DeliveryState(int DeliveryId, int BranchId, int OrderHeaderId, int CustomerId, byte Status);

public sealed record SupplierWrite
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? ContactName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record PurchaseHeaderWrite
{
    public required int BranchId { get; init; }
    public required int WarehouseId { get; init; }
    public required int SupplierId { get; init; }
    public required string PurchaseNo { get; init; }
    public required DateTime PurchaseDate { get; init; }
    public string? SupplierInvoiceNo { get; init; }
    public required decimal SubTotal { get; init; }
    public required decimal DiscountAmount { get; init; }
    public required decimal TaxAmount { get; init; }
    public required decimal TotalAmount { get; init; }
    public string? Remarks { get; init; }
}

public sealed record PurchaseRowWrite(int ItemId, int VariantId, decimal Quantity, decimal Rate, decimal DiscountAmount, decimal TaxPercentage, decimal TaxAmount, decimal LineTotal);

public sealed record PurchaseState(int HeaderId, int BranchId, int WarehouseId, byte Status, int? InventoryHeaderId);

public sealed record CustomerWrite
{
    public int BranchId { get; init; }
    public int UserId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public byte CustomerType { get; init; } = 1;
    public bool IsActive { get; init; } = true;
}

public sealed record AddressWrite
{
    public required int CustomerId { get; init; }
    public required string Label { get; init; }
    public required string RecipientName { get; init; }
    public required string Phone { get; init; }
    public required string AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? Area { get; init; }
    public required string City { get; init; }
    public string? PostalCode { get; init; }
    public bool IsDefaultShipping { get; init; }
    public bool IsDefaultBilling { get; init; }
}

public sealed record CouponWrite
{
    public required int BranchId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required byte DiscountType { get; init; }
    public required decimal DiscountValue { get; init; }
    public decimal? MaxDiscountAmount { get; init; }
    public decimal MinOrderAmount { get; init; }
    public int? UsageLimit { get; init; }
    public int? PerCustomerLimit { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record PromotionWrite
{
    public required int BranchId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required byte DiscountType { get; init; }
    public required decimal DiscountValue { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; } = true;
    public IReadOnlyList<int> ItemIds { get; init; } = [];
}

public sealed record OrderRowState(long RowId, int ItemId, int VariantId, string ItemName, string? ItemNameBn, decimal Quantity, decimal Rate, decimal DiscountAmount, decimal TaxPercentage);

public sealed record OrderTotals(decimal SubTotal, decimal DiscountAmount, decimal TaxAmount, decimal DeliveryCharge, decimal TotalAmount);
