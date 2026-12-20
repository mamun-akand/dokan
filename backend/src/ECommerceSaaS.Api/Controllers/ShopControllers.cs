using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Api.Middleware;
using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerceSaaS.Api.Controllers;


[Route("api/customers")]
public sealed class CustomersController : ApiControllerBase
{
    private readonly ICustomerService _customers;

    public CustomersController(ICustomerService customers) => _customers = customers;

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> Me(CancellationToken ct) =>
        Ok(Success(await _customers.MeAsync(Tenant, ct)));

    [HttpPut("me")]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> UpdateMe(SaveCustomerRequest request, CancellationToken ct) =>
        Ok(Success(await _customers.UpdateMeAsync(Tenant, request, ct), "Profile updated"));

    [HttpPut("me/invoice-email")]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> SetInvoiceEmail(EmailInvoicesRequest request, CancellationToken ct) =>
        Ok(Success(await _customers.SetEmailInvoicesAsync(Tenant, request.Enabled, ct), request.Enabled ? "Invoices will be emailed" : "Invoice email turned off"));

    [HttpGet("me/addresses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressResponse>>>> MyAddresses(CancellationToken ct) =>
        Ok(Success(await _customers.MyAddressesAsync(Tenant, ct)));

    [HttpPost("me/addresses")]
    public async Task<ActionResult<ApiResponse<AddressResponse>>> AddAddress(SaveAddressRequest request, CancellationToken ct) =>
        Ok(Success(await _customers.AddMyAddressAsync(Tenant, request, ct), "Address saved"));

    [HttpPut("me/addresses/{addressId:int}")]
    public async Task<ActionResult<ApiResponse<AddressResponse>>> UpdateAddress(int addressId, SaveAddressRequest request, CancellationToken ct) =>
        Ok(Success(await _customers.UpdateMyAddressAsync(Tenant, addressId, request, ct), "Address updated"));

    [HttpDelete("me/addresses/{addressId:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteAddress(int addressId, CancellationToken ct)
    {
        await _customers.DeleteMyAddressAsync(Tenant, addressId, ct);

        return Ok(Success("Address removed"));
    }


    [HttpGet]
    [RequirePermission(CommercePermissions.CustomerRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<CustomerResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _customers.SearchAsync(Tenant, query, ct)));

    [HttpGet("{customerId:int}")]
    [RequirePermission(CommercePermissions.CustomerRead)]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> Get(int customerId, CancellationToken ct) =>
        Ok(Success(await _customers.GetAsync(Tenant, customerId, ct)));

    [HttpPost]
    [RequirePermission(CommercePermissions.CustomerManage)]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> Create(SaveCustomerRequest request, CancellationToken ct)
    {
        var customer = await _customers.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { customerId = customer.CustomerId }, Success(customer, "Customer created"));
    }

    [HttpPut("{customerId:int}")]
    [RequirePermission(CommercePermissions.CustomerManage)]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> Update(int customerId, SaveCustomerRequest request, CancellationToken ct) =>
        Ok(Success(await _customers.UpdateAsync(Tenant, customerId, request, ct), "Customer updated"));
}

[Route("api/cart")]
public sealed class CartController : ApiControllerBase
{
    private readonly ICartService _cart;

    public CartController(ICartService cart) => _cart = cart;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Get(CancellationToken ct) => Ok(Success(await _cart.GetAsync(Tenant, ct)));

    [HttpPost("items")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Add(AddCartItemRequest request, CancellationToken ct) =>
        Ok(Success(await _cart.AddAsync(Tenant, request, ct), "Added to cart"));

    [HttpPut("items/{cartItemId:int}")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Update(int cartItemId, UpdateCartItemRequest request, CancellationToken ct) =>
        Ok(Success(await _cart.SetQuantityAsync(Tenant, cartItemId, request.Quantity, ct)));

    [HttpDelete("items/{cartItemId:int}")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Remove(int cartItemId, CancellationToken ct) =>
        Ok(Success(await _cart.RemoveAsync(Tenant, cartItemId, ct), "Removed"));

    [HttpDelete]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Clear(CancellationToken ct) => Ok(Success(await _cart.ClearAsync(Tenant, ct), "Cart cleared"));

    [HttpPost("coupon")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Coupon(ApplyCouponRequest request, CancellationToken ct) =>
        Ok(Success(await _cart.ApplyCouponAsync(Tenant, request.Code, ct)));

    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Validate(CancellationToken ct) => Ok(Success(await _cart.ValidateAsync(Tenant, ct)));

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpPost("quote")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Quote(QuoteCartRequest request, CancellationToken ct) =>
        Ok(Success(await _cart.QuoteAsync(Tenant, request, ct)));

    [HttpPost("merge")]
    public async Task<ActionResult<ApiResponse<CartResponse>>> Merge(MergeCartRequest request, CancellationToken ct) =>
        Ok(Success(await _cart.MergeAsync(Tenant, request, ct)));
}

[Route("api/shop")]
public sealed class ShopController : ApiControllerBase
{
    private readonly IShopService _shop;

    public ShopController(IShopService shop) => _shop = shop;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<ShopResponse>>> Get(CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "shop"), StaleKeys.Catalog, (sp, c) => sp.GetRequiredService<IShopService>().GetAsync(tenant, c), ct)));
    }
}

[Route("api/orders")]
public sealed class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;
    private readonly IInvoiceService _invoices;
    private readonly CheckoutOnce _once;

    public OrdersController(IOrderService orders, IInvoiceService invoices, CheckoutOnce once)
    {
        _orders = orders;
        _invoices = invoices;
        _once = once;
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Checkout(CheckoutRequest request, CancellationToken ct)
    {
        // The app may retry through the database's wake-up; the same ClientOrderId can only ever become one order.
        var order = await _once.RunAsync(Tenant, request.ClientOrderId, () => _orders.CheckoutAsync(Tenant, request, ct));

        return CreatedAtAction(nameof(Get), new { headerId = order.HeaderId }, Success(order, "Order placed"));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderListResponse>>>> Mine([FromQuery] PageQuery query, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.ForUser(tenant, "orders-mine", Request.QueryString.Value), StaleKeys.Orders, (sp, c) => sp.GetRequiredService<IOrderService>().MyOrdersAsync(tenant, query, c), ct)));
    }

    [HttpGet("{headerId:int}")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Get(int headerId, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.ForUser(tenant, "order", headerId.ToString()), StaleKeys.Orders, (sp, c) => sp.GetRequiredService<IOrderService>().GetAsync(tenant, headerId, c), ct)));
    }

    [HttpGet("{headerId:int}/tracking")]
    public async Task<ActionResult<ApiResponse<TrackingResponse>>> Track(int headerId, CancellationToken ct) =>
        Ok(Success(await _orders.TrackAsync(Tenant, headerId, ct)));

    [HttpGet("{headerId:int}/invoice")]
    [Produces("application/pdf")]
    public async Task<IActionResult> Invoice(int headerId, CancellationToken ct)
    {
        var invoice = await _invoices.GetAsync(Tenant, headerId, ct);

        return File(invoice.Content, "application/pdf", invoice.FileName);
    }

    [HttpPost("{headerId:int}/cancel-mine")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> CancelMine(int headerId, CancelOrderRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.CancelMineAsync(Tenant, headerId, request, ct), "Order cancelled"));

    [HttpPut("{headerId:int}/mine")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> EditMine(int headerId, EditMyOrderRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.EditMineAsync(Tenant, headerId, request, ct), "Order updated"));

    [HttpPost("{headerId:int}/reopen")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Reopen(int headerId, CancellationToken ct) =>
        Ok(Success(await _orders.ReopenMineAsync(Tenant, headerId, ct), "Order re-opened"));

    [HttpPost("counter-sale")]
    [RequirePermission(CommercePermissions.OrderUpdate)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> CounterSale(CounterSaleRequest request, CancellationToken ct)
    {
        var order = await _once.RunAsync(Tenant, request.ClientSaleId, () => _orders.CounterSaleAsync(Tenant, request, ct));

        return CreatedAtAction(nameof(Get), new { headerId = order.HeaderId }, Success(order, "Sale recorded"));
    }

    [HttpPost("{headerId:int}/requests/{requestId:int}")]
    [RequirePermission(CommercePermissions.OrderUpdate)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> ResolveRequest(int headerId, int requestId, ResolveRequestRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.ResolveRequestAsync(Tenant, headerId, requestId, request, ct), request.Available ? "Item added" : "Marked not available"));


    [HttpGet]
    [RequirePermission(CommercePermissions.OrderRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderListResponse>>>> Search([FromQuery] OrderFilter filter, [FromQuery] PageQuery query, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "orders", Request.QueryString.Value), StaleKeys.Orders, (sp, c) => sp.GetRequiredService<IOrderService>().SearchAsync(tenant, filter, query, c), ct)));
    }

    [HttpPut("{headerId:int}/status")]
    [RequirePermission(CommercePermissions.OrderUpdate)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> UpdateStatus(int headerId, UpdateOrderStatusRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.UpdateStatusAsync(Tenant, headerId, request, ct), "Order updated"));

    [HttpPost("{headerId:int}/returns")]
    [RequirePermission(CommercePermissions.OrderUpdate)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Return(int headerId, ReturnOrderRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.ReturnAsync(Tenant, headerId, request, ct), "Return recorded"));

    [HttpPut("{headerId:int}/lines")]
    [RequirePermission(CommercePermissions.OrderUpdate)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Adjust(int headerId, AdjustOrderRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.AdjustAsync(Tenant, headerId, request, ct), "Order adjusted"));

    [HttpPost("{headerId:int}/cancel")]
    [RequirePermission(CommercePermissions.OrderCancel)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Cancel(int headerId, CancelOrderRequest request, CancellationToken ct) =>
        Ok(Success(await _orders.CancelAsync(Tenant, headerId, request, ct), "Order cancelled"));
}

[Route("api/payments")]
public sealed class PaymentsController : ApiControllerBase
{
    private readonly IPaymentService _payments;

    public PaymentsController(IPaymentService payments) => _payments = payments;

    [HttpGet("order/{orderHeaderId:int}")]
    public async Task<ActionResult<ApiResponse<PaymentResponse>>> ForOrder(int orderHeaderId, CancellationToken ct) =>
        Ok(Success(await _payments.GetForOrderAsync(Tenant, orderHeaderId, ct)));

    [HttpPost("order/{orderHeaderId:int}/initiate")]
    public async Task<ActionResult<ApiResponse<InitiatePaymentResponse>>> Initiate(int orderHeaderId, CancellationToken ct) =>
        Ok(Success(await _payments.InitiateAsync(Tenant, orderHeaderId, ct)));

    [HttpPost("order/{orderHeaderId:int}/confirm-cash")]
    [RequirePermission(CommercePermissions.PaymentConfirm)]
    public async Task<ActionResult<ApiResponse<PaymentResponse>>> ConfirmCash(int orderHeaderId, CashPaymentRequest? request, CancellationToken ct) =>
        Ok(Success(await _payments.ConfirmCashAsync(Tenant, orderHeaderId, request ?? new CashPaymentRequest(), ct), "Cash recorded"));

    [HttpPost("callback/{provider}")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<string>>> Callback(string provider, ProviderCallbackRequest callback, CancellationToken ct)
    {
        var applied = await _payments.HandleCallbackAsync(provider, callback, ct);

        return Ok(Success(applied ? "applied" : "duplicate"));
    }
}

[Route("api/deliveries")]
public sealed class DeliveriesController : ApiControllerBase
{
    private readonly IDeliveryService _deliveries;

    public DeliveriesController(IDeliveryService deliveries) => _deliveries = deliveries;

    [HttpGet]
    [RequirePermission(CommercePermissions.DeliveryRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<DeliveryResponse>>>> Search([FromQuery] byte? status, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _deliveries.SearchAsync(Tenant, status, query, ct)));

    [HttpGet("{deliveryId:int}")]
    public async Task<ActionResult<ApiResponse<DeliveryResponse>>> Get(int deliveryId, CancellationToken ct) =>
        Ok(Success(await _deliveries.GetAsync(Tenant, deliveryId, ct)));

    [HttpGet("order/{orderHeaderId:int}")]
    public async Task<ActionResult<ApiResponse<DeliveryResponse>>> ForOrder(int orderHeaderId, CancellationToken ct) =>
        Ok(Success(await _deliveries.GetForOrderAsync(Tenant, orderHeaderId, ct)));

    [HttpPut("{deliveryId:int}/assign")]
    [RequirePermission(CommercePermissions.DeliveryUpdate)]
    public async Task<ActionResult<ApiResponse<DeliveryResponse>>> Assign(int deliveryId, AssignDeliveryRequest request, CancellationToken ct) =>
        Ok(Success(await _deliveries.AssignAsync(Tenant, deliveryId, request, ct), "Delivery assigned"));

    [HttpPut("{deliveryId:int}/status")]
    [RequirePermission(CommercePermissions.DeliveryUpdate)]
    public async Task<ActionResult<ApiResponse<DeliveryResponse>>> UpdateStatus(int deliveryId, UpdateDeliveryStatusRequest request, CancellationToken ct) =>
        Ok(Success(await _deliveries.UpdateStatusAsync(Tenant, deliveryId, request, ct), "Delivery updated"));
}

[Route("api/coupons")]
public sealed class CouponsController : ApiControllerBase
{
    private readonly ICouponService _coupons;
    private readonly ICustomerService _customers;

    public CouponsController(ICouponService coupons, ICustomerService customers)
    {
        _coupons = coupons;
        _customers = customers;
    }

    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<CouponCheckResponse>>> Validate([FromQuery] string code, [FromQuery] decimal orderAmount, CancellationToken ct)
    {
        var me = await _customers.MeAsync(Tenant, ct);

        return Ok(Success(await _coupons.CheckAsync(Tenant, code, orderAmount, me.CustomerId, ct)));
    }

    [HttpGet]
    [RequirePermission(CommercePermissions.CouponRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<CouponResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _coupons.SearchAsync(Tenant, query, ct)));

    [HttpGet("{couponId:int}")]
    [RequirePermission(CommercePermissions.CouponRead)]
    public async Task<ActionResult<ApiResponse<CouponResponse>>> Get(int couponId, CancellationToken ct) =>
        Ok(Success(await _coupons.GetAsync(Tenant, couponId, ct)));

    [HttpPost]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<CouponResponse>>> Create(SaveCouponRequest request, CancellationToken ct)
    {
        var coupon = await _coupons.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { couponId = coupon.CouponId }, Success(coupon, "Coupon created"));
    }

    [HttpPut("{couponId:int}")]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<CouponResponse>>> Update(int couponId, SaveCouponRequest request, CancellationToken ct) =>
        Ok(Success(await _coupons.UpdateAsync(Tenant, couponId, request, ct), "Coupon updated"));

    [HttpDelete("{couponId:int}")]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int couponId, CancellationToken ct)
    {
        await _coupons.DeleteAsync(Tenant, couponId, ct);

        return Ok(Success("Coupon deleted"));
    }
}

[Route("api/offers")]
public sealed class OffersController : ApiControllerBase
{
    private readonly ICouponService _coupons;

    public OffersController(ICouponService coupons) => _coupons = coupons;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OfferBanner>>>> Active(CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "offers"), StaleKeys.Catalog, (sp, c) => sp.GetRequiredService<ICouponService>().ActiveOffersAsync(tenant, c), ct)));
    }
}

[Route("api/promotions")]
public sealed class PromotionsController : ApiControllerBase
{
    private readonly ICouponService _coupons;

    public PromotionsController(ICouponService coupons) => _coupons = coupons;

    [HttpGet]
    [RequirePermission(CommercePermissions.CouponRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PromotionResponse>>>> List(CancellationToken ct) =>
        Ok(Success(await _coupons.ListPromotionsAsync(Tenant, ct)));

    [HttpPost]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<PromotionResponse>>> Create(SavePromotionRequest request, CancellationToken ct) =>
        Ok(Success(await _coupons.CreatePromotionAsync(Tenant, request, ct), "Promotion created"));

    [HttpPut("{promotionId:int}")]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<PromotionResponse>>> Update(int promotionId, SavePromotionRequest request, CancellationToken ct) =>
        Ok(Success(await _coupons.UpdatePromotionAsync(Tenant, promotionId, request, ct), "Promotion updated"));

    [HttpDelete("{promotionId:int}")]
    [RequirePermission(CommercePermissions.CouponManage)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int promotionId, CancellationToken ct)
    {
        await _coupons.DeletePromotionAsync(Tenant, promotionId, ct);

        return Ok(Success("Promotion deleted"));
    }
}

[Route("api/reports")]
[RequirePermission(CommercePermissions.ReportRead)]
public sealed class ReportsController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("sales-summary")]
    public async Task<ActionResult<ApiResponse<SalesSummaryResponse>>> SalesSummary([FromQuery] ReportRange range, CancellationToken ct) =>
        Ok(Success(await _reports.SalesSummaryAsync(Tenant, range, ct)));

    [HttpGet("sales-by-branch")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesByBranchRow>>>> SalesByBranch([FromQuery] ReportRange range, CancellationToken ct) =>
        Ok(Success(await _reports.SalesByBranchAsync(Tenant, range, ct)));

    [HttpGet("top-items")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TopItemRow>>>> TopItems([FromQuery] ReportRange range, [FromQuery] int take = 10, CancellationToken ct = default) =>
        Ok(Success(await _reports.TopItemsAsync(Tenant, range, take, ct)));

    [HttpGet("current-stock")]
    public async Task<ActionResult<ApiResponse<PagedResult<Application.DTOs.Inventory.StockResponse>>>> CurrentStock([FromQuery] int? warehouseId, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _reports.CurrentStockAsync(Tenant, warehouseId, query, ct)));

    [HttpGet("low-stock")]
    public async Task<ActionResult<ApiResponse<PagedResult<Application.DTOs.Inventory.StockResponse>>>> LowStock([FromQuery] int? warehouseId, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _reports.LowStockAsync(Tenant, warehouseId, query, ct)));

    [HttpGet("purchase-summary")]
    public async Task<ActionResult<ApiResponse<PurchaseSummaryResponse>>> PurchaseSummary([FromQuery] ReportRange range, CancellationToken ct) =>
        Ok(Success(await _reports.PurchaseSummaryAsync(Tenant, range, ct)));

    [HttpGet("order-summary")]
    public async Task<ActionResult<ApiResponse<OrderSummaryResponse>>> OrderSummary([FromQuery] ReportRange range, CancellationToken ct) =>
        Ok(Success(await _reports.OrderSummaryAsync(Tenant, range, ct)));

    [HttpGet("customer-summary")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CustomerSummaryRow>>>> CustomerSummary([FromQuery] ReportRange range, [FromQuery] int take = 10, CancellationToken ct = default) =>
        Ok(Success(await _reports.CustomerSummaryAsync(Tenant, range, take, ct)));
}
