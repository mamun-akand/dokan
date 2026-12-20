namespace ECommerceSaaS.Application.DTOs.Commerce;


public sealed record AddCartItemRequest
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; } = 1;
}

public sealed record UpdateCartItemRequest
{
    public decimal Quantity { get; init; }
}

public sealed record ApplyCouponRequest
{
    public string? Code { get; init; }
}

public sealed record QuoteLine
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }
}

public sealed record QuoteCartRequest
{
    public IReadOnlyList<QuoteLine> Lines { get; init; } = [];
    public string? CouponCode { get; init; }
}

public sealed record MergeCartRequest
{
    public IReadOnlyList<QuoteLine> Lines { get; init; } = [];
}

public sealed record ShopResponse
{
    public required int AccountId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string CurrencyCode { get; init; }
    public string? LogoUrl { get; init; }
    public string? Phone { get; init; }
    public required IReadOnlyList<ECommerceSaaS.Application.DTOs.Auth.AuthBranchResponse> Branches { get; init; }
    public required int ActiveBranchId { get; init; }
    public required decimal DeliveryCharge { get; init; }
    public decimal? FreeDeliveryAbove { get; init; }
}

public sealed record CartLineResponse
{
    public int CartItemId { get; init; }
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public string? ImageUrl { get; init; }
    public string? UnitShortName { get; init; }
    public string? UnitShortNameBn { get; init; }
    public decimal Quantity { get; init; }
    public decimal Rate { get; init; }
    public decimal Mrp { get; init; }
    public decimal AddedRate { get; init; }
    public bool PriceChanged { get; init; }
    public decimal LineAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public string? PromotionName { get; init; }
    public string? PromotionNameBn { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal LineTotal { get; init; }
    public decimal Available { get; init; }
    public bool IsSellable { get; init; }
}

public sealed record CartIssue
{
    public int CartItemId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public decimal? Available { get; init; }
}

public sealed record CartSummary
{
    public int ItemCount { get; init; }
    public decimal SubTotal { get; init; }
    public decimal LineDiscount { get; init; }
    public string? CouponCode { get; init; }
    public decimal CouponDiscount { get; init; }
    public string? CouponMessage { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal DeliveryCharge { get; init; }
    public decimal? FreeDeliveryAbove { get; init; }
    public decimal Total { get; init; }
    public decimal Savings { get; init; }
}

public sealed record CartResponse
{
    public int CartId { get; init; }
    public int BranchId { get; init; }
    public int WarehouseId { get; init; }
    public IReadOnlyList<CartLineResponse> Items { get; init; } = [];
    public IReadOnlyList<CartIssue> Issues { get; init; } = [];
    public CartSummary Summary { get; init; } = new();
    public bool CanCheckout { get; init; }
}


public sealed record CheckoutRequest
{
    public int? AddressId { get; init; }
    public SaveAddressRequest? Address { get; init; }
    public string PaymentMethod { get; init; } = "CashOnDelivery";
    public string? Notes { get; init; }
    public bool AcknowledgePriceChanges { get; init; }

    /// <summary>Things the customer wants that the shop does not list ("Olive oil 1 L" x 2).</summary>
    public IReadOnlyList<RequestedItem>? Requests { get; init; }

    /// <summary>Set by the app before it sends; the same id on a retry never makes a second order.</summary>
    public string? ClientOrderId { get; init; }
}

public sealed record OrderRowResponse
{
    public long RowId { get; init; }
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameBn { get; init; }
    public string? VariantName { get; init; }
    public string? VariantNameBn { get; init; }
    public string? ImageUrl { get; init; }
    public decimal Quantity { get; init; }
    public decimal Rate { get; init; }
    public decimal Mrp { get; init; }
    public decimal LineAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed record OrderStatusHistoryResponse
{
    public byte FromStatus { get; init; }
    public byte ToStatus { get; init; }
    public string ToStatusName { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime At { get; init; }
}

public sealed record ShippingResponse
{
    public string Name { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string AddressLine1 { get; init; } = string.Empty;
    public string? AddressLine2 { get; init; }
    public string? Area { get; init; }
    public string City { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
}

public sealed record OrderResponse
{
    public int HeaderId { get; init; }
    public string OrderNo { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public int BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public string? BranchNameBn { get; init; }
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? CustomerPhone { get; init; }
    public decimal SubTotal { get; init; }
    public decimal DiscountAmount { get; init; }
    public string? CouponCode { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal DeliveryCharge { get; init; }
    public decimal TotalAmount { get; init; }
    public byte PaymentMethod { get; init; }
    public string PaymentMethodName { get; init; } = string.Empty;
    public byte PaymentStatus { get; init; }
    public string PaymentStatusName { get; init; } = string.Empty;
    public ShippingResponse Shipping { get; init; } = new();
    public string? Notes { get; init; }
    public string? CancelReason { get; init; }
    public bool CanCancel { get; init; }

    /// <summary>The customer may still change the items (the shop has not confirmed yet).</summary>
    public bool CanEdit { get; init; }

    /// <summary>The customer cancelled it themselves and may bring it back.</summary>
    public bool CanReopen { get; init; }

    /// <summary>1 the app, 2 a counter sale.</summary>
    public byte Channel { get; init; } = 1;
    public IReadOnlyList<OrderRequestResponse> Requests { get; init; } = [];
    public IReadOnlyList<OrderRowResponse> Rows { get; init; } = [];
    public IReadOnlyList<OrderStatusHistoryResponse> History { get; init; } = [];
    public DeliveryResponse? Delivery { get; init; }
    public PaymentResponse? Payment { get; init; }
}

public sealed record OrderListResponse
{
    public int HeaderId { get; init; }
    public string OrderNo { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public int BranchId { get; init; }
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public int ItemCount { get; init; }
    public byte PaymentMethod { get; init; }
    public byte PaymentStatus { get; init; }
    public decimal PaidAmount { get; init; }
    public string? FirstImageUrl { get; init; }
}

public sealed record OrderFilter
{
    public byte? Status { get; init; }
    public bool? Due { get; init; }
    public int? CustomerId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

public sealed record UpdateOrderStatusRequest
{
    public string Status { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public bool CashCollected { get; init; } = true;
    public decimal? AmountPaid { get; init; }
}

public sealed record CashPaymentRequest
{
    public decimal? Amount { get; init; }
}

public sealed record ReturnLine
{
    public int RowId { get; init; }
    public decimal Quantity { get; init; }
}

public sealed record ReturnOrderRequest
{
    public IReadOnlyList<ReturnLine> Lines { get; init; } = [];
    public string? Reason { get; init; }
}

public sealed record CancelOrderRequest
{
    public string? Reason { get; init; }
}

public sealed record TrackingStep
{
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public DateTime? At { get; init; }
    public bool Done { get; init; }
    public bool Current { get; init; }
}

public sealed record TrackingResponse
{
    public string OrderNo { get; init; } = string.Empty;
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public IReadOnlyList<TrackingStep> Steps { get; init; } = [];
    public DeliveryResponse? Delivery { get; init; }
}


public sealed record PaymentResponse
{
    public int PaymentId { get; init; }
    public int OrderHeaderId { get; init; }
    public byte Method { get; init; }
    public string MethodName { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public decimal PaidAmount { get; init; }
    public decimal RefundedAmount { get; init; }
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public string? ProviderReference { get; init; }
    public DateTime? PaidAt { get; init; }
}

public sealed record InitiatePaymentResponse
{
    public int PaymentId { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string ProviderReference { get; init; } = string.Empty;
    public string? RedirectUrl { get; init; }
}

public sealed record ProviderCallbackRequest
{
    public string ProviderReference { get; init; } = string.Empty;
    public string TransactionId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Signature { get; init; } = string.Empty;
}


public sealed record DeliveryStatusHistoryResponse
{
    public byte FromStatus { get; init; }
    public byte ToStatus { get; init; }
    public string ToStatusName { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime At { get; init; }
}

public sealed record DeliveryResponse
{
    public int DeliveryId { get; init; }
    public int OrderHeaderId { get; init; }
    public int BranchId { get; init; }
    public string OrderNo { get; init; } = string.Empty;
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public string? CourierName { get; init; }
    public string? RiderName { get; init; }
    public string? RiderPhone { get; init; }
    public string? TrackingNo { get; init; }
    public DateTime? ExpectedAt { get; init; }
    public DateTime? DeliveredAt { get; init; }
    public string ShippingCity { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public IReadOnlyList<DeliveryStatusHistoryResponse> History { get; init; } = [];
}

public sealed record AssignDeliveryRequest
{
    public string? CourierName { get; init; }
    public string? RiderName { get; init; }
    public string? RiderPhone { get; init; }
    public string? TrackingNo { get; init; }
    public DateTime? ExpectedAt { get; init; }
}

public sealed record UpdateDeliveryStatusRequest
{
    public string Status { get; init; } = string.Empty;
    public string? Remarks { get; init; }
}


public sealed record CouponResponse
{
    public int CouponId { get; init; }
    public int BranchId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public byte DiscountType { get; init; }
    public decimal DiscountValue { get; init; }
    public decimal? MaxDiscountAmount { get; init; }
    public decimal MinOrderAmount { get; init; }
    public int? UsageLimit { get; init; }
    public int? PerCustomerLimit { get; init; }
    public int UsedCount { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; }
}

public sealed record SaveCouponRequest
{
    public int BranchId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public byte DiscountType { get; init; } = 1;
    public decimal DiscountValue { get; init; }
    public decimal? MaxDiscountAmount { get; init; }
    public decimal MinOrderAmount { get; init; }
    public int? UsageLimit { get; init; }
    public int? PerCustomerLimit { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record CouponCheckResponse
{
    public bool Valid { get; init; }
    public string? Code { get; init; }
    public string? Name { get; init; }
    public string? NameBn { get; init; }
    public decimal DiscountAmount { get; init; }
    public string? Message { get; init; }
}

public sealed record PromotionResponse
{
    public int PromotionId { get; init; }
    public int BranchId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public byte DiscountType { get; init; }
    public decimal DiscountValue { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<int> ItemIds { get; init; } = [];
}

public sealed record SavePromotionRequest
{
    public int BranchId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public byte DiscountType { get; init; } = 1;
    public decimal DiscountValue { get; init; }
    public DateTime? StartsAt { get; init; }
    public DateTime? EndsAt { get; init; }
    public bool IsActive { get; init; } = true;
    public IReadOnlyList<int> ItemIds { get; init; } = [];
}


public sealed record ReportRange
{
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public int? BranchId { get; init; }
}

public sealed record SalesSummaryResponse
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public int Orders { get; init; }
    public int CancelledOrders { get; init; }
    public decimal Revenue { get; init; }
    public decimal Discount { get; init; }
    public decimal Tax { get; init; }
    public decimal DeliveryCharges { get; init; }
    public decimal AverageOrder { get; init; }
    public IReadOnlyList<SalesByDayRow> ByDay { get; init; } = [];
}

public sealed record SalesByDayRow(DateTime Date, int Orders, decimal Revenue);

public sealed record SalesByBranchRow(int BranchId, string BranchName, string? BranchNameBn, int Orders, decimal Revenue);

public sealed record TopItemRow(int ItemId, string Name, string? NameBn, string? ImageUrl, decimal Quantity, decimal Revenue, int Orders);

public sealed record PurchaseSummaryResponse(DateTime From, DateTime To, int Purchases, decimal Amount, decimal Paid, IReadOnlyList<SupplierSpendRow> BySupplier);

public sealed record SupplierSpendRow(int SupplierId, string Name, string? NameBn, int Purchases, decimal Amount);

public sealed record OrderStatusCountRow(byte Status, string StatusName, int Count, decimal Amount);

public sealed record OrderSummaryResponse(IReadOnlyList<OrderStatusCountRow> ByStatus, int Today, decimal TodayRevenue, int AwaitingConfirmation, int OutForDelivery, int DueCount, decimal DueAmount);

public sealed record CustomerSummaryRow(int CustomerId, string Name, string? Phone, int Orders, decimal Spent, DateTime? LastOrderAt);


public sealed record AdjustOrderLine
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }
}

public sealed record RequestedItem
{
    public string Name { get; init; } = string.Empty;
    public decimal Quantity { get; init; } = 1;
}

public sealed record OrderRequestResponse
{
    public int RequestId { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Quantity { get; init; }

    /// <summary>1 asked, 2 added to the order, 3 not available.</summary>
    public byte Status { get; init; }
    public string StatusName { get; init; } = string.Empty;
    public int? ItemId { get; init; }
    public decimal? AddedQuantity { get; init; }
    public decimal? Rate { get; init; }
}

/// <summary>Staff answer a request: add it (an item from the list, how many, at what price) or say it is not available.</summary>
public sealed record ResolveRequestRequest
{
    public bool Available { get; init; } = true;
    public int? ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal? Quantity { get; init; }
    public decimal? Rate { get; init; }
}

/// <summary>A customer changing their own order before the shop confirms it: the full list they want now.</summary>
public sealed record EditMyOrderRequest
{
    public IReadOnlyList<AdjustOrderLine> Lines { get; init; } = [];
    public string? Notes { get; init; }

    /// <summary>More items to ask the shop for (added to any already asked).</summary>
    public IReadOnlyList<RequestedItem>? Requests { get; init; }
}

/// <summary>A sale rung up at the counter (a walk-in, or an order that came by phone or social media).</summary>
public sealed record CounterSaleRequest
{
    /// <summary>A registered customer; otherwise the name and phone below go on the invoice.</summary>
    public int? CustomerId { get; init; }
    public string? Name { get; init; }
    public string? Phone { get; init; }
    public IReadOnlyList<CounterSaleLine> Lines { get; init; } = [];

    /// <summary>Taka off the whole bill.</summary>
    public decimal Discount { get; init; }
    public string? Notes { get; init; }

    /// <summary>Set by the app before it sends; the same id on a retry never makes a second sale.</summary>
    public string? ClientSaleId { get; init; }
}

public sealed record CounterSaleLine
{
    public int ItemId { get; init; }
    public int VariantId { get; init; }
    public decimal Quantity { get; init; }

    /// <summary>A price the staff member typed; null uses the shop's price.</summary>
    public decimal? Rate { get; init; }
}

public sealed record AdjustOrderRequest
{
    public IReadOnlyList<AdjustOrderLine> Lines { get; init; } = [];
    public string? Reason { get; init; }
}

public sealed record OfferBanner
{
    public string Kind { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? TitleBn { get; init; }
    public string Subtitle { get; init; } = string.Empty;
    public string? SubtitleBn { get; init; }
    public string? Code { get; init; }
    public DateTime? EndsAt { get; init; }
}
