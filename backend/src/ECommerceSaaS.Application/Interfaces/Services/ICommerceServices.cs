using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public interface IInventoryService
{
    Task<PostedInventory> PostAsync(TenantContext tenant, InventoryHeaderWrite header, IReadOnlyList<InventoryLine> lines, CancellationToken ct);

    Task<InventoryHeaderResponse> OpeningStockAsync(TenantContext tenant, OpeningStockRequest request, CancellationToken ct);
    Task<InventoryHeaderResponse> AdjustAsync(TenantContext tenant, AdjustmentRequest request, CancellationToken ct);
    Task<InventoryHeaderResponse> DamageAsync(TenantContext tenant, DamageRequest request, CancellationToken ct);
    Task<InventoryHeaderResponse> TransferAsync(TenantContext tenant, TransferRequest request, CancellationToken ct);
    Task<InventoryHeaderResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct);
    Task<PagedResult<InventoryHeaderResponse>> SearchAsync(TenantContext tenant, InventoryFilter filter, PageQuery query, CancellationToken ct);
}

public interface IStockService
{
    Task<PagedResult<StockResponse>> SearchAsync(TenantContext tenant, int? warehouseId, int? itemId, PageQuery query, CancellationToken ct);
    Task<IReadOnlyList<StockResponse>> ForItemAsync(TenantContext tenant, int itemId, CancellationToken ct);
    Task<PagedResult<StockResponse>> LowAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct);
    Task<PagedResult<StockMovementResponse>> HistoryAsync(TenantContext tenant, int itemId, int? warehouseId, PageQuery query, CancellationToken ct);
}

public interface ISupplierService
{
    Task<PagedResult<SupplierResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);
    Task<SupplierResponse> GetAsync(TenantContext tenant, int supplierId, CancellationToken ct);
    Task<SupplierResponse> CreateAsync(TenantContext tenant, SaveSupplierRequest request, CancellationToken ct);
    Task<SupplierResponse> UpdateAsync(TenantContext tenant, int supplierId, SaveSupplierRequest request, CancellationToken ct);
}

public interface IPurchaseService
{
    Task<PurchaseResponse> CreateAsync(TenantContext tenant, CreatePurchaseRequest request, CancellationToken ct);
    Task<PurchaseResponse> PostAsync(TenantContext tenant, int headerId, CancellationToken ct);
    Task<PurchaseResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct);
    Task<PagedResult<PurchaseResponse>> SearchAsync(TenantContext tenant, int? supplierId, DateTime? from, DateTime? to, PageQuery query, CancellationToken ct);
}

public interface ICustomerService
{
    Task<CustomerResponse> MeAsync(TenantContext tenant, CancellationToken ct);
    Task<CustomerResponse> UpdateMeAsync(TenantContext tenant, SaveCustomerRequest request, CancellationToken ct);
    Task<CustomerResponse> SetEmailInvoicesAsync(TenantContext tenant, bool enabled, CancellationToken ct);
    Task<IReadOnlyList<AddressResponse>> MyAddressesAsync(TenantContext tenant, CancellationToken ct);
    Task<AddressResponse> AddMyAddressAsync(TenantContext tenant, SaveAddressRequest request, CancellationToken ct);
    Task<AddressResponse> UpdateMyAddressAsync(TenantContext tenant, int addressId, SaveAddressRequest request, CancellationToken ct);
    Task DeleteMyAddressAsync(TenantContext tenant, int addressId, CancellationToken ct);

    Task<PagedResult<CustomerResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);
    Task<CustomerResponse> GetAsync(TenantContext tenant, int customerId, CancellationToken ct);
    Task<CustomerResponse> CreateAsync(TenantContext tenant, SaveCustomerRequest request, CancellationToken ct);
    Task<CustomerResponse> UpdateAsync(TenantContext tenant, int customerId, SaveCustomerRequest request, CancellationToken ct);
}

public interface ICartService
{
    Task<CartResponse> GetAsync(TenantContext tenant, CancellationToken ct);
    Task<CartResponse> AddAsync(TenantContext tenant, AddCartItemRequest request, CancellationToken ct);
    Task<CartResponse> SetQuantityAsync(TenantContext tenant, int cartItemId, decimal quantity, CancellationToken ct);
    Task<CartResponse> RemoveAsync(TenantContext tenant, int cartItemId, CancellationToken ct);
    Task<CartResponse> ClearAsync(TenantContext tenant, CancellationToken ct);
    Task<CartResponse> ApplyCouponAsync(TenantContext tenant, string? code, CancellationToken ct);
    Task<CartResponse> ValidateAsync(TenantContext tenant, CancellationToken ct);
    Task<CartResponse> QuoteAsync(TenantContext tenant, QuoteCartRequest request, CancellationToken ct);
    Task<CartResponse> MergeAsync(TenantContext tenant, MergeCartRequest request, CancellationToken ct);
}

public interface IShopService
{
    Task<ShopResponse> GetAsync(TenantContext tenant, CancellationToken ct);
}

public interface IOrderService
{
    Task<OrderResponse> CheckoutAsync(TenantContext tenant, CheckoutRequest request, CancellationToken ct);
    Task<OrderResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct);
    Task<PagedResult<OrderListResponse>> MyOrdersAsync(TenantContext tenant, PageQuery query, CancellationToken ct);
    Task<TrackingResponse> TrackAsync(TenantContext tenant, int headerId, CancellationToken ct);
    Task<OrderResponse> CancelMineAsync(TenantContext tenant, int headerId, CancelOrderRequest request, CancellationToken ct);
    Task<OrderResponse> EditMineAsync(TenantContext tenant, int headerId, EditMyOrderRequest request, CancellationToken ct);
    Task<OrderResponse> ReopenMineAsync(TenantContext tenant, int headerId, CancellationToken ct);

    Task<PagedResult<OrderListResponse>> SearchAsync(TenantContext tenant, OrderFilter filter, PageQuery query, CancellationToken ct);
    Task<OrderResponse> UpdateStatusAsync(TenantContext tenant, int headerId, UpdateOrderStatusRequest request, CancellationToken ct);
    Task<OrderResponse> CancelAsync(TenantContext tenant, int headerId, CancelOrderRequest request, CancellationToken ct);
    Task<OrderResponse> AdjustAsync(TenantContext tenant, int headerId, AdjustOrderRequest request, CancellationToken ct);
    Task<OrderResponse> ReturnAsync(TenantContext tenant, int headerId, ReturnOrderRequest request, CancellationToken ct);
    Task<OrderResponse> ResolveRequestAsync(TenantContext tenant, int headerId, int requestId, ResolveRequestRequest request, CancellationToken ct);
    Task<OrderResponse> CounterSaleAsync(TenantContext tenant, CounterSaleRequest request, CancellationToken ct);
}

public interface IPaymentService
{
    Task<PaymentResponse> GetForOrderAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct);
    Task<InitiatePaymentResponse> InitiateAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct);
    Task<PaymentResponse> ConfirmCashAsync(TenantContext tenant, int orderHeaderId, CashPaymentRequest request, CancellationToken ct);
    Task<bool> HandleCallbackAsync(string provider, ProviderCallbackRequest callback, CancellationToken ct);
}

public interface IPaymentProvider
{
    string Name { get; }
    Task<ProviderInitiation> InitiateAsync(PaymentState payment, CancellationToken ct);
    bool VerifySignature(ProviderCallbackRequest callback);
}

public sealed record ProviderInitiation(string ProviderReference, string? RedirectUrl);

public interface IDeliveryService
{
    Task<DeliveryResponse> GetAsync(TenantContext tenant, int deliveryId, CancellationToken ct);
    Task<DeliveryResponse> GetForOrderAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct);
    Task<PagedResult<DeliveryResponse>> SearchAsync(TenantContext tenant, byte? status, PageQuery query, CancellationToken ct);
    Task<DeliveryResponse> AssignAsync(TenantContext tenant, int deliveryId, AssignDeliveryRequest request, CancellationToken ct);
    Task<DeliveryResponse> UpdateStatusAsync(TenantContext tenant, int deliveryId, UpdateDeliveryStatusRequest request, CancellationToken ct);
}

public interface ICouponService
{
    Task<IReadOnlyList<OfferBanner>> ActiveOffersAsync(TenantContext tenant, CancellationToken ct);

    Task<CouponCheckResponse> CheckAsync(TenantContext tenant, string code, decimal orderAmount, int customerId, CancellationToken ct);

    Task<PagedResult<CouponResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);
    Task<CouponResponse> GetAsync(TenantContext tenant, int couponId, CancellationToken ct);
    Task<CouponResponse> CreateAsync(TenantContext tenant, SaveCouponRequest request, CancellationToken ct);
    Task<CouponResponse> UpdateAsync(TenantContext tenant, int couponId, SaveCouponRequest request, CancellationToken ct);
    Task DeleteAsync(TenantContext tenant, int couponId, CancellationToken ct);

    Task<IReadOnlyList<PromotionResponse>> ListPromotionsAsync(TenantContext tenant, CancellationToken ct);
    Task<PromotionResponse> CreatePromotionAsync(TenantContext tenant, SavePromotionRequest request, CancellationToken ct);
    Task<PromotionResponse> UpdatePromotionAsync(TenantContext tenant, int promotionId, SavePromotionRequest request, CancellationToken ct);
    Task DeletePromotionAsync(TenantContext tenant, int promotionId, CancellationToken ct);
}

public interface IReportService
{
    Task<SalesSummaryResponse> SalesSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct);
    Task<IReadOnlyList<SalesByBranchRow>> SalesByBranchAsync(TenantContext tenant, ReportRange range, CancellationToken ct);
    Task<IReadOnlyList<TopItemRow>> TopItemsAsync(TenantContext tenant, ReportRange range, int take, CancellationToken ct);
    Task<PagedResult<StockResponse>> CurrentStockAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct);
    Task<PagedResult<StockResponse>> LowStockAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct);
    Task<PurchaseSummaryResponse> PurchaseSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct);
    Task<OrderSummaryResponse> OrderSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct);
    Task<IReadOnlyList<CustomerSummaryRow>> CustomerSummaryAsync(TenantContext tenant, ReportRange range, int take, CancellationToken ct);
}

public interface IPushService
{
    Task RegisterDeviceAsync(TenantContext tenant, RegisterDeviceRequest request, CancellationToken ct);

    Task ForgetDeviceAsync(TenantContext tenant, ForgetDeviceRequest request, CancellationToken ct);

    Task NewOrderAsync(TenantContext tenant, OrderResponse order, CancellationToken ct);

    Task OrderStatusAsync(TenantContext tenant, OrderResponse order, CancellationToken ct);

    /// <summary>Tells the shop's staff a customer changed their order (not a ring: it is not a new order).</summary>
    Task OrderChangedAsync(TenantContext tenant, OrderResponse order, CancellationToken ct);
}
