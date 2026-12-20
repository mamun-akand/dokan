using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IUnitOfWork
{
    Task<IUnitOfWorkScope> BeginAsync(CancellationToken ct);
}

public interface IUnitOfWorkScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public interface INumberSeriesRepository
{
    Task<string> NextAsync(int accountId, int branchId, string seriesCode, CancellationToken ct);
}

public interface IStockRepository
{
    Task<IReadOnlyList<StockLevel>> GetLevelsAsync(int accountId, IReadOnlyList<StockKey> keys, CancellationToken ct);

    Task<decimal?> ApplyDeltaAsync(int accountId, int branchId, int warehouseId, int itemId, int variantId, decimal delta, decimal? rate, int actingUserId, CancellationToken ct);

    Task<PagedResult<StockResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, int? warehouseId, int? itemId, bool lowOnly, PageQuery query, CancellationToken ct);

    Task<IReadOnlyList<StockResponse>> ForItemAsync(int accountId, IReadOnlySet<int>? branchIds, int itemId, CancellationToken ct);

    Task<PagedResult<StockMovementResponse>> HistoryAsync(int accountId, IReadOnlySet<int>? branchIds, int itemId, int? warehouseId, PageQuery query, CancellationToken ct);
}

public interface IInventoryRepository
{
    Task<int> InsertHeaderAsync(int accountId, InventoryHeaderWrite write, byte status, int actingUserId, CancellationToken ct);

    Task InsertRowsAsync(int accountId, int headerId, int branchId, int warehouseId, IReadOnlyList<PostedInventoryLine> lines, IReadOnlyList<InventoryLine> source, short direction, int actingUserId, CancellationToken ct);

    Task MarkPostedAsync(int accountId, int headerId, decimal totalQuantity, decimal totalAmount, int actingUserId, CancellationToken ct);

    Task LinkCounterAsync(int accountId, int headerId, int counterHeaderId, CancellationToken ct);

    Task<InventoryHeaderResponse?> GetAsync(int accountId, int headerId, CancellationToken ct);

    Task<PagedResult<InventoryHeaderResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, InventoryFilter filter, PageQuery query, CancellationToken ct);

    Task<IReadOnlySet<int>> ItemsWithOpeningStockAsync(int accountId, int warehouseId, IReadOnlyList<int> itemIds, CancellationToken ct);
}

public interface ISupplierRepository
{
    Task<PagedResult<SupplierResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct);
    Task<SupplierResponse?> GetAsync(int accountId, int supplierId, CancellationToken ct);
    Task<bool> CodeExistsAsync(int accountId, string code, int? exceptSupplierId, CancellationToken ct);
    Task<int> InsertAsync(int accountId, SupplierWrite write, int actingUserId, CancellationToken ct);
    Task<bool> UpdateAsync(int accountId, int supplierId, SupplierWrite write, int actingUserId, CancellationToken ct);
}

public interface IPurchaseRepository
{
    Task<int> InsertAsync(int accountId, PurchaseHeaderWrite header, IReadOnlyList<PurchaseRowWrite> rows, byte status, int actingUserId, CancellationToken ct);
    Task<PurchaseState?> GetStateAsync(int accountId, int headerId, CancellationToken ct);
    Task<IReadOnlyList<PurchaseRowWrite>> GetRowsAsync(int accountId, int headerId, CancellationToken ct);
    Task MarkPostedAsync(int accountId, int headerId, int inventoryHeaderId, int actingUserId, CancellationToken ct);
    Task<PurchaseResponse?> GetAsync(int accountId, int headerId, CancellationToken ct);
    Task<PagedResult<PurchaseResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, int? supplierId, DateTime? from, DateTime? to, PageQuery query, CancellationToken ct);
}

public interface ICustomerRepository
{
    Task<CustomerResponse?> GetAsync(int accountId, int customerId, CancellationToken ct);
    Task<CustomerResponse?> GetByUserAsync(int accountId, int userId, CancellationToken ct);
    Task<PagedResult<CustomerResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct);
    Task<int> InsertAsync(int accountId, CustomerWrite write, int actingUserId, CancellationToken ct);
    Task<bool> UpdateAsync(int accountId, int customerId, CustomerWrite write, int actingUserId, CancellationToken ct);
    Task<bool> SetEmailInvoicesAsync(int accountId, int customerId, bool enabled, int actingUserId, CancellationToken ct);

    Task<IReadOnlyList<AddressResponse>> ListAddressesAsync(int accountId, int customerId, CancellationToken ct);
    Task<AddressResponse?> GetAddressAsync(int accountId, int customerId, int addressId, CancellationToken ct);
    Task<int> InsertAddressAsync(int accountId, AddressWrite write, int actingUserId, CancellationToken ct);
    Task<bool> UpdateAddressAsync(int accountId, int addressId, AddressWrite write, int actingUserId, CancellationToken ct);
    Task<bool> DeleteAddressAsync(int accountId, int customerId, int addressId, int actingUserId, CancellationToken ct);
    Task ClearDefaultsAsync(int accountId, int customerId, int exceptAddressId, bool shipping, bool billing, CancellationToken ct);
}

public interface ICatalogLookupRepository
{
    Task<IReadOnlyList<SellableItem>> GetSellableAsync(int accountId, IReadOnlyList<PriceKey> keys, CancellationToken ct);
    Task<IReadOnlyList<ActivePromotion>> GetActivePromotionsAsync(int accountId, int branchId, IReadOnlyList<int> itemIds, DateTime nowUtc, CancellationToken ct);
    Task<DeliveryTerms?> GetDeliveryTermsAsync(int accountId, int branchId, CancellationToken ct);
    Task<int?> GetDefaultWarehouseIdAsync(int accountId, int branchId, CancellationToken ct);
}

public interface ICartRepository
{
    Task<CartHeader?> GetActiveAsync(int accountId, int customerId, CancellationToken ct);
    Task<int> CreateAsync(int accountId, int customerId, int branchId, int warehouseId, int actingUserId, CancellationToken ct);
    Task MoveToBranchAsync(int accountId, int cartId, int branchId, int warehouseId, CancellationToken ct);
    Task<IReadOnlyList<CartLine>> GetLinesAsync(int accountId, int cartId, CancellationToken ct);
    Task<int> AddLineAsync(int accountId, int cartId, int branchId, int itemId, int variantId, decimal quantity, decimal addedRate, int actingUserId, CancellationToken ct);
    Task<bool> SetQuantityAsync(int accountId, int cartId, int cartItemId, decimal quantity, int actingUserId, CancellationToken ct);
    Task<bool> RemoveLineAsync(int accountId, int cartId, int cartItemId, CancellationToken ct);
    Task ClearAsync(int accountId, int cartId, CancellationToken ct);
    Task SetCouponAsync(int accountId, int cartId, string? code, CancellationToken ct);
    Task MarkCheckedOutAsync(int accountId, int cartId, CancellationToken ct);
}

public interface ICouponRepository
{
    Task<CouponRow?> GetByCodeAsync(int accountId, string code, CancellationToken ct);
    Task<IReadOnlyList<CouponRow>> ListActiveAsync(int accountId, int branchId, DateTime nowUtc, CancellationToken ct);
    Task<int> CountUsesByCustomerAsync(int accountId, int couponId, int customerId, CancellationToken ct);
    Task<bool> TryConsumeAsync(int accountId, int couponId, CancellationToken ct);
    Task InsertUsageAsync(int accountId, int branchId, int couponId, int customerId, int orderHeaderId, decimal discountAmount, int actingUserId, CancellationToken ct);

    Task<PagedResult<CouponResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct);
    Task<CouponResponse?> GetAsync(int accountId, int couponId, CancellationToken ct);
    Task<bool> CodeExistsAsync(int accountId, string code, int? exceptCouponId, CancellationToken ct);
    Task<int> InsertAsync(int accountId, CouponWrite write, int actingUserId, CancellationToken ct);
    Task<bool> UpdateAsync(int accountId, int couponId, CouponWrite write, int actingUserId, CancellationToken ct);
    Task<bool> DeleteAsync(int accountId, int couponId, int actingUserId, CancellationToken ct);

    Task<IReadOnlyList<PromotionResponse>> ListPromotionsAsync(int accountId, CancellationToken ct);
    Task<PromotionResponse?> GetPromotionAsync(int accountId, int promotionId, CancellationToken ct);
    Task<int> InsertPromotionAsync(int accountId, PromotionWrite write, int actingUserId, CancellationToken ct);
    Task<bool> UpdatePromotionAsync(int accountId, int promotionId, PromotionWrite write, int actingUserId, CancellationToken ct);
    Task<bool> DeletePromotionAsync(int accountId, int promotionId, int actingUserId, CancellationToken ct);
}

public interface IOrderRepository
{
    Task<int> InsertAsync(int accountId, OrderHeaderWrite header, IReadOnlyList<OrderRowWrite> rows, int actingUserId, CancellationToken ct);
    Task InsertHistoryAsync(int accountId, int branchId, int headerId, byte fromStatus, byte toStatus, string? remarks, int actingUserId, CancellationToken ct);
    Task<OrderState?> GetStateAsync(int accountId, int headerId, CancellationToken ct);
    Task<IReadOnlyList<OrderLineState>> GetLinesAsync(int accountId, int headerId, CancellationToken ct);
    Task<IReadOnlyList<OrderRowState>> GetRowStatesAsync(int accountId, int headerId, CancellationToken ct);
    Task UpdateRowAsync(int accountId, long rowId, decimal quantity, decimal lineAmount, decimal discountAmount, decimal taxAmount, decimal lineTotal, CancellationToken ct);
    Task DeleteRowAsync(int accountId, long rowId, CancellationToken ct);
    Task InsertRowsAsync(int accountId, int headerId, int branchId, int warehouseId, IReadOnlyList<OrderRowWrite> rows, int actingUserId, CancellationToken ct);
    Task SetTotalsAsync(int accountId, int headerId, OrderTotals totals, int actingUserId, CancellationToken ct);
    Task SetStatusAsync(int accountId, int headerId, byte status, int actingUserId, CancellationToken ct);
    Task SetInventoryHeaderAsync(int accountId, int headerId, int inventoryHeaderId, CancellationToken ct);
    Task SetCancelledAsync(int accountId, int headerId, string? reason, int returnInventoryHeaderId, int actingUserId, CancellationToken ct);
    Task SetDeliveredAsync(int accountId, int headerId, DateTime at, CancellationToken ct);
    Task SetPaymentStatusAsync(int accountId, int headerId, byte paymentStatus, int actingUserId, CancellationToken ct);

    Task<OrderResponse?> GetAsync(int accountId, int headerId, CancellationToken ct);
    Task<PagedResult<OrderListResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, OrderFilter filter, PageQuery query, CancellationToken ct);
    Task<IReadOnlyList<OrderStatusHistoryResponse>> HistoryAsync(int accountId, int headerId, CancellationToken ct);

    Task InsertRequestsAsync(int accountId, int branchId, int headerId, IReadOnlyList<RequestedItem> requests, int actingUserId, CancellationToken ct);
    Task<OrderRequestState?> GetRequestAsync(int accountId, int headerId, int requestId, CancellationToken ct);
    /// <summary>Answers a request still asked; false when someone answered it first.</summary>
    Task<bool> ResolveRequestAsync(int accountId, int requestId, byte status, int? itemId, decimal? addedQuantity, decimal? rate, int actingUserId, CancellationToken ct);
    Task SetNotesAsync(int accountId, int headerId, string? notes, int actingUserId, CancellationToken ct);

    /// <summary>Back from Cancelled to Pending: the cancellation is wiped (reason, when, the stock return).
    /// False when the order is no longer Cancelled (a second tap, or it was re-opened already).</summary>
    Task<bool> ReopenAsync(int accountId, int headerId, int actingUserId, CancellationToken ct);

    /// <summary>Holds the order for this transaction if it is still in [status]; false if it has moved on.
    /// Two requests that both checked the status first cannot then both act on it.</summary>
    Task<bool> ClaimIfStatusAsync(int accountId, int headerId, byte status, int actingUserId, CancellationToken ct);

    /// <summary>Who moved the order to Cancelled most recently (0 when unknown).</summary>
    Task<int> CancelledByAsync(int accountId, int headerId, CancellationToken ct);
}

public interface IPaymentRepository
{
    Task<int> InsertAsync(int accountId, PaymentWrite write, int actingUserId, CancellationToken ct);
    Task<PaymentState?> GetForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct);
    Task<PaymentState?> GetByReferenceAsync(string provider, string providerReference, CancellationToken ct);
    Task SetReferenceAsync(int accountId, int paymentId, string providerReference, CancellationToken ct);
    Task SetAmountAsync(int accountId, int paymentId, decimal amount, CancellationToken ct);
    Task<bool> TransactionExistsAsync(string provider, string providerTransactionId, CancellationToken ct);
    Task InsertTransactionAsync(PaymentTransactionWrite write, int actingUserId, CancellationToken ct);
    Task SetStatusAsync(int accountId, int paymentId, byte status, decimal paidAmount, DateTime? paidAt, int actingUserId, CancellationToken ct);
    Task<PaymentResponse?> GetAsync(int accountId, int paymentId, CancellationToken ct);
    Task<PaymentResponse?> GetResponseForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct);
}

public interface IDeliveryRepository
{
    Task<int> InsertAsync(int accountId, int branchId, int orderHeaderId, int customerId, int actingUserId, CancellationToken ct);
    Task<DeliveryState?> GetStateAsync(int accountId, int deliveryId, CancellationToken ct);
    Task<DeliveryState?> GetStateForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct);
    Task AssignAsync(int accountId, int deliveryId, AssignDeliveryRequest request, int actingUserId, CancellationToken ct);
    Task SetStatusAsync(int accountId, int deliveryId, byte status, DateTime? deliveredAt, int actingUserId, CancellationToken ct);
    Task InsertHistoryAsync(int accountId, int branchId, int deliveryId, byte fromStatus, byte toStatus, string? remarks, int actingUserId, CancellationToken ct);
    Task<DeliveryResponse?> GetAsync(int accountId, int deliveryId, CancellationToken ct);
    Task<DeliveryResponse?> GetForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct);
    Task<PagedResult<DeliveryResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, byte? status, PageQuery query, CancellationToken ct);
}

public interface IReportRepository
{
    Task<SalesSummaryResponse> SalesSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime from, DateTime to, CancellationToken ct);
    Task<IReadOnlyList<SalesByBranchRow>> SalesByBranchAsync(int accountId, IReadOnlySet<int>? branchIds, DateTime from, DateTime to, CancellationToken ct);
    Task<IReadOnlyList<TopItemRow>> TopItemsAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime from, DateTime to, int take, CancellationToken ct);
    Task<PurchaseSummaryResponse> PurchaseSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime from, DateTime to, CancellationToken ct);
    Task<OrderSummaryResponse> OrderSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime todayFromUtc, CancellationToken ct);
    Task<IReadOnlyList<CustomerSummaryRow>> CustomerSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime from, DateTime to, int take, CancellationToken ct);
}
