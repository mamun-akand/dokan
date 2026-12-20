using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _orders;
    private readonly ICartRepository _carts;
    private readonly CartService _cart;
    private readonly CartPricer _pricer;
    private readonly ICatalogLookupRepository _catalog;
    private readonly CustomerService _customers;
    private readonly ICouponRepository _coupons;
    private readonly IPaymentRepository _payments;
    private readonly IDeliveryRepository _deliveries;
    private readonly INumberSeriesRepository _numbers;
    private readonly IInventoryService _inventory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _users;
    private readonly IPushService _push;
    private readonly PaymentOptions _paymentOptions;
    private readonly IInvoiceMailQueue _invoiceMail;
    private readonly TimeProvider _clock;
    private readonly ICustomerRepository _customerRecords;
    private readonly IPricingService _pricing;
    private readonly ILogger<OrderService> _logger;

    private const string WalkInCode = "WALK-IN";
    private const int MaxRequests = 20;

    public OrderService(IOrderRepository orders, ICartRepository carts, CartService cart, CartPricer pricer, ICatalogLookupRepository catalog, CustomerService customers, ICouponRepository coupons, IPaymentRepository payments, IDeliveryRepository deliveries, INumberSeriesRepository numbers, IInventoryService inventory, IUnitOfWork unitOfWork, IUserRepository users, IPushService push, PaymentOptions paymentOptions, IInvoiceMailQueue invoiceMail, TimeProvider clock, ILogger<OrderService> logger, ICustomerRepository customerRecords, IPricingService pricing)
    {
        _customerRecords = customerRecords;
        _pricing = pricing;
        _users = users;
        _push = push;
        _paymentOptions = paymentOptions;
        _invoiceMail = invoiceMail;
        _orders = orders;
        _carts = carts;
        _cart = cart;
        _pricer = pricer;
        _catalog = catalog;
        _customers = customers;
        _coupons = coupons;
        _payments = payments;
        _deliveries = deliveries;
        _numbers = numbers;
        _inventory = inventory;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<OrderResponse> CheckoutAsync(TenantContext tenant, CheckoutRequest request, CancellationToken ct)
    {
        var user = await _users.GetAsync(tenant.AccountId, tenant.UserId, ct);

        if (string.IsNullOrWhiteSpace(user?.Phone))
        {
            throw new ValidationException("phone", "Add your mobile number to place an order");
        }

        var customer = await _customers.MeAsync(tenant, ct);
        var header = await _cart.HeaderAsync(tenant, ct);
        var address = await ShippingAddressAsync(tenant, customer, request, ct);
        var paymentMethod = ParsePaymentMethod(request.PaymentMethod);
        var requests = CleanRequests(request.Requests, 0);

        if (paymentMethod == PaymentMethod.Online && !_paymentOptions.OnlineEnabled)
        {
            throw new ValidationException("paymentMethod", "Online payment is not available yet - choose cash on delivery");
        }

        await using var scope = await _unitOfWork.BeginAsync(ct);

        var priced = await _cart.PriceAsync(tenant, header, ct);

        if (priced.Lines.Count == 0)
        {
            throw new ValidationException("Your cart is empty");
        }

        if (priced.Blocked)
        {
            var first = priced.Issues.First(i => i.Code != CartIssueCodes.PriceChanged);
            throw new ConflictException(first.Message);
        }

        if (priced.HasPriceChanges && !request.AcknowledgePriceChanges)
        {
            throw new ConflictException("Some prices have changed - review your cart and try again");
        }

        var orderNo = await _numbers.NextAsync(tenant.AccountId, header.BranchId, SeriesCodes.Order, ct);
        var summary = priced.Summary;

        var write = new OrderHeaderWrite
        {
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            CustomerId = customer.CustomerId,
            OrderNo = orderNo,
            Status = OrderStatus.Pending,
            SubTotal = summary.SubTotal,
            DiscountAmount = summary.CouponDiscount,
            CouponId = priced.Coupon?.CouponId,
            CouponCode = priced.Coupon?.Code,
            TaxAmount = summary.TaxAmount,
            DeliveryCharge = summary.DeliveryCharge,
            TotalAmount = summary.Total,
            PaymentMethod = paymentMethod,
            ShippingName = address.RecipientName,
            ShippingPhone = address.Phone,
            ShippingAddressLine1 = address.AddressLine1,
            ShippingAddressLine2 = address.AddressLine2,
            ShippingArea = address.Area,
            ShippingCity = address.City,
            ShippingPostalCode = address.PostalCode,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
        };

        var rows = priced.Lines.Select(p => new OrderRowWrite
        {
            ItemId = p.Line.ItemId,
            VariantId = p.Line.VariantId,
            ItemName = p.Item!.Name,
            ItemNameBn = p.Item.NameBn,
            VariantName = p.Item.VariantName,
            VariantNameBn = p.Item.VariantNameBn,
            ImageUrl = p.Item.ImageUrl,
            Quantity = p.Line.Quantity,
            Rate = Money.Rate(p.Price!.SellingPrice),
            Mrp = p.Price.Mrp,
            LineAmount = p.LineAmount,
            DiscountAmount = p.Discount,
            PromotionId = p.Promotion?.PromotionId,
            TaxPercentage = p.Item.TaxPercentage,
            TaxAmount = p.Tax,
            LineTotal = p.LineTotal,
        }).ToList();

        var headerId = await _orders.InsertAsync(tenant.AccountId, write, rows, tenant.UserId, ct);

        var posted = await _inventory.PostAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            TransactionType = InventoryTransactionType.Sales,
            ReferenceNo = orderNo,
            SourceDocumentType = "Order",
            SourceHeaderId = headerId,
        }, rows.Select(r => new InventoryLine(r.ItemId, r.VariantId, r.Quantity, r.Rate)).ToList(), ct);

        await _orders.SetInventoryHeaderAsync(tenant.AccountId, headerId, posted.HeaderId, ct);

        await _orders.InsertHistoryAsync(tenant.AccountId, header.BranchId, headerId, 0, OrderStatus.Pending, "Order placed", tenant.UserId, ct);

        if (requests.Count > 0)
        {
            await _orders.InsertRequestsAsync(tenant.AccountId, header.BranchId, headerId, requests, tenant.UserId, ct);
        }

        if (priced.Coupon is { } coupon && summary.CouponDiscount > 0)
        {
            if (!await _coupons.TryConsumeAsync(tenant.AccountId, coupon.CouponId, ct))
            {
                throw new ConflictException("This coupon has just been fully used");
            }

            await _coupons.InsertUsageAsync(tenant.AccountId, header.BranchId, coupon.CouponId, customer.CustomerId, headerId, summary.CouponDiscount, tenant.UserId, ct);
        }

        var provider = paymentMethod == PaymentMethod.Online ? PaymentProviders.Mock : PaymentProviders.Cash;
        await _payments.InsertAsync(tenant.AccountId, new PaymentWrite(header.BranchId, headerId, customer.CustomerId, paymentMethod, provider, summary.Total, null), tenant.UserId, ct);

        await _carts.MarkCheckedOutAsync(tenant.AccountId, header.CartId, ct);
        await scope.CommitAsync(ct);

        _logger.LogInformation("Order {OrderNo} placed by customer {CustomerId} for {Total}", orderNo, customer.CustomerId, summary.Total);

        var order = await GetAsync(tenant, headerId, ct);

        await _push.NewOrderAsync(tenant, order, ct);

        return order;
    }

    public async Task<OrderResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var order = await _orders.GetAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");
        await EnsureCanSeeAsync(tenant, order.CustomerId, order.BranchId, ct);

        var fromApp = order.Channel == OrderChannel.App;

        return order with
        {
            CanCancel = fromApp && OrderStatus.CustomerMayCancel(order.Status),
            CanEdit = fromApp && order.Status == OrderStatus.Pending,
            CanReopen = fromApp && order.Status == OrderStatus.Cancelled && await CustomerMayReopenAsync(tenant, order.HeaderId, order.CustomerId, order.PaymentStatus, ct),
        };
    }

    // Only the customer's own cancellation can be undone by them, and only while no money has moved.
    private async Task<bool> CustomerMayReopenAsync(TenantContext tenant, int headerId, int customerId, byte paymentStatus, CancellationToken ct)
    {
        if (paymentStatus != PaymentStatus.Pending || tenant.IsGuest)
        {
            return false;
        }

        var customer = await _customerRecords.GetAsync(tenant.AccountId, customerId, ct);

        return customer is not null && customer.UserId == tenant.UserId && await _orders.CancelledByAsync(tenant.AccountId, headerId, ct) == tenant.UserId;
    }

    public async Task<PagedResult<OrderListResponse>> MyOrdersAsync(TenantContext tenant, PageQuery query, CancellationToken ct)
    {
        var me = await _customers.MeAsync(tenant, ct);

        return await _orders.SearchAsync(tenant.AccountId, null, new OrderFilter { CustomerId = me.CustomerId }, query, ct);
    }

    public async Task<TrackingResponse> TrackAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var order = await GetAsync(tenant, headerId, ct);
        var reached = order.History.GroupBy(h => h.ToStatus).ToDictionary(g => g.Key, g => g.Min(h => h.At));

        byte[] path = order.Status == OrderStatus.Cancelled
            ? [OrderStatus.Pending, OrderStatus.Cancelled]
            : [OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.OutForDelivery, OrderStatus.Delivered];

        var steps = path.Select(s => new TrackingStep
        {
            Status = s,
            StatusName = OrderStatus.ToName(s),
            At = reached.TryGetValue(s, out var at) ? at : null,
            Done = reached.ContainsKey(s) || (order.Status == OrderStatus.Completed && s == OrderStatus.Delivered),
            Current = s == order.Status,
        }).ToList();

        return new TrackingResponse { OrderNo = order.OrderNo, Status = order.Status, StatusName = order.StatusName, Steps = steps, Delivery = order.Delivery };
    }

    public async Task<OrderResponse> CancelMineAsync(TenantContext tenant, int headerId, CancelOrderRequest request, CancellationToken ct)
    {
        var me = await _customers.MeAsync(tenant, ct);
        var state = await _orders.GetStateAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");

        if (state.CustomerId != me.CustomerId)
        {
            throw new NotFoundException("Order");
        }

        if (!OrderStatus.CustomerMayCancel(state.Status))
        {
            throw new ConflictException("This order is already being prepared and cannot be cancelled from here");
        }

        await CancelInsideAsync(tenant, state, request.Reason ?? "Cancelled by customer", ct);

        return await GetAsync(tenant, headerId, ct);
    }

    public async Task<OrderResponse> EditMineAsync(TenantContext tenant, int headerId, EditMyOrderRequest request, CancellationToken ct)
    {
        var state = await MyStateAsync(tenant, headerId, ct);

        if (state.Status != OrderStatus.Pending)
        {
            throw new ConflictException("The shop has already accepted this order - call the shop to change it");
        }

        if (request.Lines.Any(l => l.Quantity < 0))
        {
            throw new ValidationException("Quantity cannot be negative");
        }

        var wanted = request.Lines
            .GroupBy(l => new PriceKey(l.ItemId, l.VariantId))
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        if (wanted.Values.All(q => q <= 0))
        {
            throw new ValidationException("Nothing left in the order - cancel it instead");
        }

        var order = await _orders.GetAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");
        var requests = CleanRequests(request.Requests, order.Requests.Count);

        await using var scope = await _unitOfWork.BeginAsync(ct);

        // The shop may have accepted it since the check above; holding it here settles who was first.
        if (!await _orders.ClaimIfStatusAsync(tenant.AccountId, headerId, OrderStatus.Pending, tenant.UserId, ct))
        {
            throw new ConflictException("The shop has already accepted this order - call the shop to change it");
        }

        try
        {
            await ReplaceLinesAsync(tenant, state, headerId, wanted, null, "OrderEdit", "Changed by customer", ct);
        }
        catch (ConflictException exception) when (exception.Message.StartsWith("Insufficient stock", StringComparison.Ordinal))
        {
            throw new ConflictException("The shop does not have that many of one of the items - lower the amount");
        }

        if (request.Notes is not null)
        {
            await _orders.SetNotesAsync(tenant.AccountId, headerId, string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(), tenant.UserId, ct);
        }

        if (requests.Count > 0)
        {
            await _orders.InsertRequestsAsync(tenant.AccountId, state.BranchId, headerId, requests, tenant.UserId, ct);
        }

        await scope.CommitAsync(ct);

        var result = await GetAsync(tenant, headerId, ct);
        await _push.OrderChangedAsync(tenant, result, ct);

        return result;
    }

    public async Task<OrderResponse> ReopenMineAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var state = await MyStateAsync(tenant, headerId, ct);

        if (state.Status != OrderStatus.Cancelled || !await CustomerMayReopenAsync(tenant, headerId, state.CustomerId, state.PaymentStatus, ct))
        {
            throw new ConflictException("This order cannot be re-opened - place it again instead");
        }

        await using var scope = await _unitOfWork.BeginAsync(ct);

        // First, so a second tap waits here and then finds the order already re-opened.
        if (!await _orders.ReopenAsync(tenant.AccountId, headerId, tenant.UserId, ct))
        {
            throw new ConflictException("This order is already open again");
        }

        // The cancel put the stock back, so re-opening takes it again.
        var lines = await _orders.GetLinesAsync(tenant.AccountId, headerId, ct);
        var posted = await TakeStockAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = state.BranchId,
            WarehouseId = state.WarehouseId,
            TransactionType = InventoryTransactionType.Sales,
            ReferenceNo = state.OrderNo,
            SourceDocumentType = "OrderReopen",
            SourceHeaderId = headerId,
        }, lines.Select(l => new InventoryLine(l.ItemId, l.VariantId, l.Quantity, l.Rate)).ToList(), "Some items have sold out since - place the order again", ct);

        await _orders.SetInventoryHeaderAsync(tenant.AccountId, headerId, posted.HeaderId, ct);
        await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, headerId, OrderStatus.Cancelled, OrderStatus.Pending, "Re-opened by customer", tenant.UserId, ct);

        if (await _deliveries.GetStateForOrderAsync(tenant.AccountId, headerId, ct) is { Status: DeliveryStatus.Failed } delivery)
        {
            await _deliveries.SetStatusAsync(tenant.AccountId, delivery.DeliveryId, DeliveryStatus.Pending, null, tenant.UserId, ct);
            await _deliveries.InsertHistoryAsync(tenant.AccountId, state.BranchId, delivery.DeliveryId, DeliveryStatus.Failed, DeliveryStatus.Pending, "Order re-opened", tenant.UserId, ct);
        }

        await scope.CommitAsync(ct);

        _logger.LogInformation("Order {OrderNo} re-opened by customer {CustomerId}", state.OrderNo, state.CustomerId);

        var order = await GetAsync(tenant, headerId, ct);
        await _push.NewOrderAsync(tenant, order, ct);

        return order;
    }

    private async Task<OrderState> MyStateAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var me = await _customers.MeAsync(tenant, ct);
        var state = await _orders.GetStateAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");

        return state.CustomerId == me.CustomerId ? state : throw new NotFoundException("Order");
    }

    // Stock posting says which item id ran short; a person needs words.
    private async Task<PostedInventory> TakeStockAsync(TenantContext tenant, InventoryHeaderWrite header, IReadOnlyList<InventoryLine> lines, string shortMessage, CancellationToken ct)
    {
        try
        {
            return await _inventory.PostAsync(tenant, header, lines, ct);
        }
        catch (ConflictException exception) when (exception.Message.StartsWith("Insufficient stock", StringComparison.Ordinal))
        {
            throw new ConflictException(shortMessage);
        }
    }

    private static IReadOnlyList<RequestedItem> CleanRequests(IReadOnlyList<RequestedItem>? requests, int alreadyAsked)
    {
        var clean = (requests ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .Select(r => r with { Name = r.Name.Trim() })
            .ToList();

        if (clean.Count + alreadyAsked > MaxRequests)
        {
            throw new ValidationException("requests", $"Ask for at most {MaxRequests} items");
        }

        foreach (var r in clean)
        {
            if (r.Name.Length > 200)
            {
                throw new ValidationException("requests", "Keep each item name under 200 letters");
            }

            if (r.Quantity <= 0 || r.Quantity > 999)
            {
                throw new ValidationException("requests", $"{r.Name}: enter a quantity from 1 to 999");
            }
        }

        return clean;
    }

    public Task<PagedResult<OrderListResponse>> SearchAsync(TenantContext tenant, OrderFilter filter, PageQuery query, CancellationToken ct) =>
        _orders.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, filter, query, ct);

    public async Task<OrderResponse> UpdateStatusAsync(TenantContext tenant, int headerId, UpdateOrderStatusRequest request, CancellationToken ct)
    {
        var target = OrderStatus.Parse(request.Status) ?? throw new ValidationException($"Unknown status '{request.Status}'");

        if (target == OrderStatus.Cancelled)
        {
            return await CancelAsync(tenant, headerId, new CancelOrderRequest { Reason = request.Remarks }, ct);
        }

        var state = await StaffStateAsync(tenant, headerId, ct);

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await AdvanceAsync(tenant, state, target, request.Remarks, ct, request.CashCollected, request.AmountPaid);
        await scope.CommitAsync(ct);
        QueueInvoiceIfLeaving(tenant, state, target);

        return await TellCustomerAsync(tenant, headerId, ct);
    }

    internal async Task<OrderResponse> TellCustomerAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var order = await GetAsync(tenant, headerId, ct);
        await _push.OrderStatusAsync(tenant, order, ct);

        return order;
    }

    internal void QueueInvoiceIfLeaving(TenantContext tenant, OrderState before, byte target)
    {
        if (before.Status < OrderStatus.OutForDelivery && target is OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.Completed)
        {
            _invoiceMail.Enqueue(new InvoiceMailJob(tenant.AccountId, before.HeaderId, tenant.UserId));
        }
    }

    public async Task<OrderResponse> CancelAsync(TenantContext tenant, int headerId, CancelOrderRequest request, CancellationToken ct)
    {
        var state = await StaffStateAsync(tenant, headerId, ct);

        if (!OrderStatus.CanTransition(state.Status, OrderStatus.Cancelled))
        {
            throw new ConflictException($"An order that is {OrderStatus.ToName(state.Status)} cannot be cancelled");
        }

        await CancelInsideAsync(tenant, state, request.Reason ?? "Cancelled by the shop", ct);

        return await TellCustomerAsync(tenant, headerId, ct);
    }

    public async Task<OrderResponse> AdjustAsync(TenantContext tenant, int headerId, AdjustOrderRequest request, CancellationToken ct)
    {
        var state = await StaffStateAsync(tenant, headerId, ct);

        if (state.Status is not (OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing))
        {
            throw new ConflictException($"An order that is {OrderStatus.ToName(state.Status)} can no longer be changed");
        }

        if (request.Lines.Any(l => l.Quantity < 0))
        {
            throw new ValidationException("Quantity cannot be negative");
        }

        var wanted = request.Lines
            .GroupBy(l => new PriceKey(l.ItemId, l.VariantId))
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        if (wanted.Values.All(q => q <= 0))
        {
            throw new ValidationException("Nothing left to deliver - cancel the order instead");
        }

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await ReplaceLinesAsync(tenant, state, headerId, wanted, request.Reason, "OrderAdjust", "Adjusted", ct);
        await scope.CommitAsync(ct);

        return await GetAsync(tenant, headerId, ct);
    }

    public async Task<OrderResponse> ResolveRequestAsync(TenantContext tenant, int headerId, int requestId, ResolveRequestRequest request, CancellationToken ct)
    {
        var state = await StaffStateAsync(tenant, headerId, ct);

        if (state.Status is not (OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing))
        {
            throw new ConflictException($"An order that is {OrderStatus.ToName(state.Status)} can no longer be changed");
        }

        var asked = await _orders.GetRequestAsync(tenant.AccountId, headerId, requestId, ct) ?? throw new NotFoundException("Request");

        if (asked.Status != OrderRequestStatus.Asked)
        {
            throw new ConflictException("This request has already been answered");
        }

        if (!request.Available)
        {
            await using var answered = await _unitOfWork.BeginAsync(ct);

            if (!await _orders.ResolveRequestAsync(tenant.AccountId, requestId, OrderRequestStatus.NotAvailable, null, null, null, tenant.UserId, ct))
            {
                throw new ConflictException("This request has already been answered");
            }

            await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, headerId, state.Status, state.Status, Clip($"Not available: {asked.Name}"), tenant.UserId, ct);
            await answered.CommitAsync(ct);

            return await GetAsync(tenant, headerId, ct);
        }

        if (request.ItemId is not { } itemId || itemId <= 0)
        {
            throw new ValidationException("itemId", "Pick the item to add");
        }

        var quantity = request.Quantity ?? asked.Quantity;

        if (quantity <= 0)
        {
            throw new ValidationException("quantity", "Enter a quantity above zero");
        }

        if (request.Rate is < 0)
        {
            throw new ValidationException("rate", "The price cannot be negative");
        }

        var key = new PriceKey(itemId, request.VariantId);
        var current = await _orders.GetRowStatesAsync(tenant.AccountId, headerId, ct);

        if (current.Any(r => r.ItemId == key.ItemId && r.VariantId == key.VariantId))
        {
            throw new ConflictException("This item is already on the order - change its quantity instead");
        }

        var wanted = current.ToDictionary(r => new PriceKey(r.ItemId, r.VariantId), r => r.Quantity);
        wanted[key] = quantity;

        var rows = await ShopRowsAsync(tenant, state.BranchId, new Dictionary<PriceKey, decimal> { [key] = quantity }, new Dictionary<PriceKey, decimal?> { [key] = request.Rate }, ct);

        await using var scope = await _unitOfWork.BeginAsync(ct);

        // Answered first: a second tap (or a second staff member) waits here and finds it answered,
        // instead of adding the item twice.
        if (!await _orders.ResolveRequestAsync(tenant.AccountId, requestId, OrderRequestStatus.Added, itemId, quantity, rows[0].Rate, tenant.UserId, ct))
        {
            throw new ConflictException("This request has already been answered");
        }

        await ReplaceLinesAsync(tenant, state, headerId, wanted, $"asked for {asked.Name}", "OrderRequest", "Added on request", ct, rows);
        await scope.CommitAsync(ct);

        return await GetAsync(tenant, headerId, ct);
    }

    public async Task<OrderResponse> ReturnAsync(TenantContext tenant, int headerId, ReturnOrderRequest request, CancellationToken ct)
    {
        var state = await StaffStateAsync(tenant, headerId, ct);

        if (state.Status is not (OrderStatus.Shipped or OrderStatus.OutForDelivery or OrderStatus.Delivered))
        {
            throw new ConflictException($"An order that is {OrderStatus.ToName(state.Status)} cannot take a return");
        }

        var current = await _orders.GetRowStatesAsync(tenant.AccountId, headerId, ct);
        var byRow = current.ToDictionary(r => r.RowId);
        var wanted = current.ToDictionary(r => new PriceKey(r.ItemId, r.VariantId), r => r.Quantity);

        foreach (var line in request.Lines)
        {
            if (!byRow.TryGetValue(line.RowId, out var row))
            {
                throw new NotFoundException("Order line");
            }

            if (line.Quantity > row.Quantity)
            {
                throw new ValidationException("quantity", $"{row.ItemName}: only {Qty(row.Quantity)} was delivered");
            }

            wanted[new PriceKey(row.ItemId, row.VariantId)] = row.Quantity - line.Quantity;
        }

        var everything = wanted.Values.All(q => q <= 0);

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await ReplaceLinesAsync(tenant, state, headerId, wanted, request.Reason, "OrderReturn", "Returned", ct);

        if (everything)
        {
            await _orders.SetStatusAsync(tenant.AccountId, headerId, OrderStatus.Returned, tenant.UserId, ct);
            await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, headerId, state.Status, OrderStatus.Returned, request.Reason, tenant.UserId, ct);

            if (await _deliveries.GetStateForOrderAsync(tenant.AccountId, headerId, ct) is { } delivery)
            {
                await _deliveries.SetStatusAsync(tenant.AccountId, delivery.DeliveryId, DeliveryStatus.Returned, null, tenant.UserId, ct);
            }
        }

        await scope.CommitAsync(ct);

        var result = await GetAsync(tenant, headerId, ct);

        if (result.Status == OrderStatus.Returned && state.Status != OrderStatus.Returned)
        {
            await _push.OrderStatusAsync(tenant, result, ct);
        }

        return result;
    }

    // shopRows: new lines already priced by staff (a requested item); every other new line is priced as the shop sells online.
    private async Task ReplaceLinesAsync(TenantContext tenant, OrderState state, int headerId, IReadOnlyDictionary<PriceKey, decimal> wanted, string? reason, string sourceType, string label, CancellationToken ct, IReadOnlyList<OrderRowWrite>? shopRows = null)
    {
        var current = await _orders.GetRowStatesAsync(tenant.AccountId, headerId, ct);
        var currentByKey = current.ToDictionary(r => new PriceKey(r.ItemId, r.VariantId));
        var staffPriced = (shopRows ?? []).Select(r => new PriceKey(r.ItemId, r.VariantId)).ToHashSet();
        var newKeys = wanted.Keys.Where(k => !currentByKey.ContainsKey(k) && !staffPriced.Contains(k) && wanted[k] > 0).ToList();

        var priced = newKeys.Count == 0
            ? null
            : await _pricer.PriceAsync(tenant, new CartHeader(0, state.CustomerId, state.BranchId, state.WarehouseId, null), newKeys.Select((k, i) => new CartLine(i, k.ItemId, k.VariantId, wanted[k], 0m)).ToList(), ct);

        if (priced is not null && priced.Lines.Any(p => !p.Sellable))
        {
            var bad = priced.Lines.First(p => !p.Sellable);
            throw new NotFoundException($"Item {bad.Line.ItemId}");
        }

        var returns = new List<InventoryLine>();
        var takes = new List<InventoryLine>();
        var changes = new List<string>();

        foreach (var row in current)
        {
            var key = new PriceKey(row.ItemId, row.VariantId);
            var quantity = wanted.GetValueOrDefault(key, 0m);

            if (quantity == row.Quantity)
            {
                continue;
            }

            if (quantity <= 0)
            {
                returns.Add(new InventoryLine(row.ItemId, row.VariantId, row.Quantity, row.Rate));
                await _orders.DeleteRowAsync(tenant.AccountId, row.RowId, ct);
                changes.Add($"{row.ItemName} removed");
                continue;
            }

            var delta = quantity - row.Quantity;
            (delta < 0 ? returns : takes).Add(new InventoryLine(row.ItemId, row.VariantId, Math.Abs(delta), row.Rate));

            var amount = Money.Round(quantity * row.Rate);
            var discount = row.Quantity == 0 ? 0m : Money.Round(row.DiscountAmount * quantity / row.Quantity);
            var lineTax = Money.Tax(amount - discount, row.TaxPercentage);
            await _orders.UpdateRowAsync(tenant.AccountId, row.RowId, quantity, amount, discount, lineTax, amount - discount + lineTax, ct);
            changes.Add($"{row.ItemName} {Qty(row.Quantity)}→{Qty(quantity)}");
        }

        if (priced is not null)
        {
            var rows = priced.Lines.Select(p => new OrderRowWrite
            {
                ItemId = p.Line.ItemId,
                VariantId = p.Line.VariantId,
                ItemName = p.Item!.Name,
                ItemNameBn = p.Item.NameBn,
                VariantName = p.Item.VariantName,
                VariantNameBn = p.Item.VariantNameBn,
                ImageUrl = p.Item.ImageUrl,
                Quantity = p.Line.Quantity,
                Rate = Money.Rate(p.Price!.SellingPrice),
                Mrp = p.Price.Mrp,
                LineAmount = p.LineAmount,
                DiscountAmount = p.Discount,
                PromotionId = p.Promotion?.PromotionId,
                TaxPercentage = p.Item.TaxPercentage,
                TaxAmount = p.Tax,
                LineTotal = p.LineTotal,
            }).ToList();

            await _orders.InsertRowsAsync(tenant.AccountId, headerId, state.BranchId, state.WarehouseId, rows, tenant.UserId, ct);
            takes.AddRange(rows.Select(r => new InventoryLine(r.ItemId, r.VariantId, r.Quantity, r.Rate)));
            changes.AddRange(rows.Select(r => $"+{r.ItemName} ×{Qty(r.Quantity)}"));
        }

        if (shopRows is { Count: > 0 })
        {
            await _orders.InsertRowsAsync(tenant.AccountId, headerId, state.BranchId, state.WarehouseId, shopRows, tenant.UserId, ct);
            takes.AddRange(shopRows.Select(r => new InventoryLine(r.ItemId, r.VariantId, r.Quantity, r.Rate)));
            changes.AddRange(shopRows.Select(r => $"+{r.ItemName} ×{Qty(r.Quantity)}"));
        }

        if (changes.Count == 0)
        {
            return;
        }

        if (returns.Count > 0)
        {
            await _inventory.PostAsync(tenant, new InventoryHeaderWrite { BranchId = state.BranchId, WarehouseId = state.WarehouseId, TransactionType = InventoryTransactionType.SalesReturn, ReferenceNo = state.OrderNo, SourceDocumentType = sourceType, SourceHeaderId = headerId, Reason = reason }, returns, ct);
        }

        if (takes.Count > 0)
        {
            await _inventory.PostAsync(tenant, new InventoryHeaderWrite { BranchId = state.BranchId, WarehouseId = state.WarehouseId, TransactionType = InventoryTransactionType.Sales, ReferenceNo = state.OrderNo, SourceDocumentType = sourceType, SourceHeaderId = headerId, Reason = reason }, takes, ct);
        }

        var after = await _orders.GetRowStatesAsync(tenant.AccountId, headerId, ct);
        var subTotal = after.Sum(r => Money.Round(r.Quantity * r.Rate) - r.DiscountAmount);
        var tax = after.Sum(r => Money.Tax(Money.Round(r.Quantity * r.Rate) - r.DiscountAmount, r.TaxPercentage));
        // A counter sale keeps the till's discount (never more than what is left) and never has a delivery.
        var counter = state.Channel == OrderChannel.Counter;
        var couponDiscount = counter ? Math.Min(state.DiscountAmount, subTotal) : await CouponDiscountAsync(tenant, state.CouponId, subTotal, ct);
        var terms = counter ? new DeliveryTerms(0m, null) : await _catalog.GetDeliveryTermsAsync(tenant.AccountId, state.BranchId, ct) ?? new DeliveryTerms(0m, null);
        var afterCoupon = subTotal - couponDiscount;
        var delivery = after.Count == 0 || counter ? 0m : terms.FreeDeliveryAbove is { } free && afterCoupon >= free ? 0m : Money.Round(terms.DeliveryCharge);
        var totals = new OrderTotals(subTotal, couponDiscount, tax, delivery, Money.Round(afterCoupon + tax + delivery));

        await _orders.SetTotalsAsync(tenant.AccountId, headerId, totals, tenant.UserId, ct);

        var payment = await _payments.GetForOrderAsync(tenant.AccountId, headerId, ct);

        if (payment is not null && payment.Method == PaymentMethod.CashOnDelivery)
        {
            await _payments.SetAmountAsync(tenant.AccountId, payment.PaymentId, totals.TotalAmount, ct);
            var status = payment.PaidAmount <= 0 ? PaymentStatus.Pending : payment.PaidAmount >= totals.TotalAmount ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;
            await _payments.SetStatusAsync(tenant.AccountId, payment.PaymentId, status, payment.PaidAmount, null, tenant.UserId, ct);
            await _orders.SetPaymentStatusAsync(tenant.AccountId, headerId, status, tenant.UserId, ct);

            if (payment.PaidAmount > totals.TotalAmount)
            {
                changes.Add($"refund {payment.PaidAmount - totals.TotalAmount:0.##} to the customer");
            }
        }

        var remark = label + ": " + string.Join(", ", changes) + (string.IsNullOrWhiteSpace(reason) ? string.Empty : $" - {reason.Trim()}");
        await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, headerId, state.Status, state.Status, Clip(remark), tenant.UserId, ct);

        _logger.LogInformation("Order {OrderNo} {Label}: {Changes}", state.OrderNo, label, string.Join(", ", changes));
    }

    public async Task<OrderResponse> CounterSaleAsync(TenantContext tenant, CounterSaleRequest request, CancellationToken ct)
    {
        var branchId = tenant.BranchId;

        if (!tenant.CanAccessBranch(branchId))
        {
            throw new ValidationException("Pick your branch before selling");
        }

        if (request.Lines.Count == 0)
        {
            throw new ValidationException("Scan or add at least one item");
        }

        if (request.Lines.Any(l => l.Quantity <= 0))
        {
            throw new ValidationException("quantity", "Every item needs a quantity above zero");
        }

        if (request.Lines.Any(l => l.Rate is < 0) || request.Discount < 0)
        {
            throw new ValidationException("Prices and discount cannot be negative");
        }

        var warehouseId = await _catalog.GetDefaultWarehouseIdAsync(tenant.AccountId, branchId, ct)
                          ?? throw new ValidationException("This branch has no warehouse to sell from");

        var quantities = new Dictionary<PriceKey, decimal>();
        var rates = new Dictionary<PriceKey, decimal?>();

        foreach (var line in request.Lines)
        {
            var key = new PriceKey(line.ItemId, line.VariantId);
            quantities[key] = quantities.GetValueOrDefault(key) + line.Quantity;
            rates[key] = line.Rate ?? rates.GetValueOrDefault(key);
        }

        await using var scope = await _unitOfWork.BeginAsync(ct);

        var buyer = await CounterBuyerAsync(tenant, request, ct);
        var rows = await ShopRowsAsync(tenant, branchId, quantities, rates, ct);
        var subTotal = rows.Sum(r => r.LineAmount);
        var discount = Money.Round(Math.Min(request.Discount, subTotal));
        var tax = rows.Sum(r => r.TaxAmount);
        var total = Money.Round(subTotal - discount + tax);
        var orderNo = await _numbers.NextAsync(tenant.AccountId, branchId, SeriesCodes.Order, ct);
        var now = _clock.GetUtcNow().UtcDateTime;

        var headerId = await _orders.InsertAsync(tenant.AccountId, new OrderHeaderWrite
        {
            BranchId = branchId,
            WarehouseId = warehouseId,
            CustomerId = buyer.CustomerId,
            OrderNo = orderNo,
            Status = OrderStatus.Delivered,
            SubTotal = subTotal,
            DiscountAmount = discount,
            TaxAmount = tax,
            DeliveryCharge = 0m,
            TotalAmount = total,
            PaymentMethod = PaymentMethod.CashOnDelivery,
            ShippingName = buyer.Name,
            ShippingPhone = buyer.Phone,
            ShippingAddressLine1 = "Counter sale",
            ShippingCity = string.Empty,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Channel = OrderChannel.Counter,
        }, rows, tenant.UserId, ct);

        var posted = await TakeStockAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = branchId,
            WarehouseId = warehouseId,
            TransactionType = InventoryTransactionType.Sales,
            ReferenceNo = orderNo,
            SourceDocumentType = "CounterSale",
            SourceHeaderId = headerId,
        }, rows.Select(r => new InventoryLine(r.ItemId, r.VariantId, r.Quantity, r.Rate)).ToList(), ShortOnShelfMessage(rows), ct);

        await _orders.SetInventoryHeaderAsync(tenant.AccountId, headerId, posted.HeaderId, ct);
        await _orders.InsertHistoryAsync(tenant.AccountId, branchId, headerId, 0, OrderStatus.Delivered, "Sold at the counter", tenant.UserId, ct);
        await _orders.SetDeliveredAsync(tenant.AccountId, headerId, now, ct);
        await _payments.InsertAsync(tenant.AccountId, new PaymentWrite(branchId, headerId, buyer.CustomerId, PaymentMethod.CashOnDelivery, PaymentProviders.Cash, total, null), tenant.UserId, ct);

        var state = await _orders.GetStateAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");
        await RecordCashAsync(tenant, state, now, ct);

        await scope.CommitAsync(ct);

        _logger.LogInformation("Counter sale {OrderNo} to customer {CustomerId} for {Total}", orderNo, buyer.CustomerId, total);

        return await GetAsync(tenant, headerId, ct);
    }

    private static string ShortOnShelfMessage(IReadOnlyList<OrderRowWrite> rows) =>
        rows.Count == 1 ? $"Not enough {rows[0].ItemName} in stock" : "Not enough stock for one of the items - check the quantities";

    private sealed record CounterBuyer(int CustomerId, string Name, string Phone);

    // A picked customer; else the typed mobile number (found, or saved as a new customer for next time); else the walk-in.
    private async Task<CounterBuyer> CounterBuyerAsync(TenantContext tenant, CounterSaleRequest request, CancellationToken ct)
    {
        var name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        if (request.CustomerId is { } customerId)
        {
            var picked = await _customerRecords.GetAsync(tenant.AccountId, customerId, ct) ?? throw new NotFoundException("Customer");

            return new CounterBuyer(picked.CustomerId, name ?? picked.Name, phone ?? picked.Phone ?? string.Empty);
        }

        if (phone is not null)
        {
            var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());

            if (digits.Length < 10)
            {
                throw new ValidationException("phone", "Enter the full mobile number");
            }

            var last10 = digits[^10..];
            var found = await _customerRecords.SearchAsync(tenant.AccountId, new PageQuery { Search = last10, PageSize = 20 }, ct);
            var known = (
                from c in found.Items
                where c.Phone != null && new string(c.Phone.Where(char.IsAsciiDigit).ToArray()).EndsWith(last10, StringComparison.Ordinal)
                select c).FirstOrDefault();

            if (known is not null)
            {
                return new CounterBuyer(known.CustomerId, name ?? known.Name, phone);
            }

            // Someone who signed up with email or Google and added the number later has it on their
            // account, not their customer record: find them there, so the sale lands in their own orders.
            var users = await _users.SearchAsync(tenant.AccountId, new PageQuery { Search = last10, PageSize = 20 }, ct);
            var account = (
                from u in users.Items
                where u.Phone != null && new string(u.Phone.Where(char.IsAsciiDigit).ToArray()).EndsWith(last10, StringComparison.Ordinal)
                select u).FirstOrDefault();

            if (account is not null && await _customerRecords.GetByUserAsync(tenant.AccountId, account.UserId, ct) is { } theirs)
            {
                return new CounterBuyer(theirs.CustomerId, name ?? theirs.Name, phone);
            }

            var id = await _customerRecords.InsertAsync(tenant.AccountId, new CustomerWrite
            {
                BranchId = tenant.BranchId,
                UserId = account?.UserId ?? 0,
                Code = await _numbers.NextAsync(tenant.AccountId, 0, SeriesCodes.Customer, ct),
                Name = name ?? account?.FullName ?? phone,
                Phone = phone,
            }, tenant.UserId, ct);

            return new CounterBuyer(id, name ?? phone, phone);
        }

        var walkIns = await _customerRecords.SearchAsync(tenant.AccountId, new PageQuery { Search = WalkInCode, PageSize = 20 }, ct);
        var walkIn = walkIns.Items.FirstOrDefault(c => c.Code == WalkInCode);
        var walkInId = walkIn?.CustomerId ?? await _customerRecords.InsertAsync(tenant.AccountId, new CustomerWrite
        {
            Code = WalkInCode,
            Name = "Walk-in customer",
            NameBn = "সাধারণ ক্রেতা",
        }, tenant.UserId, ct);

        return new CounterBuyer(walkInId, name ?? "Walk-in customer", string.Empty);
    }

    // Lines priced by the shop itself: any active item (online or in-store only), at the staff's price or the shop's.
    private async Task<IReadOnlyList<OrderRowWrite>> ShopRowsAsync(TenantContext tenant, int branchId, IReadOnlyDictionary<PriceKey, decimal> quantities, IReadOnlyDictionary<PriceKey, decimal?> rates, CancellationToken ct)
    {
        var keys = quantities.Keys.ToList();
        var items = await _catalog.GetSellableAsync(tenant.AccountId, keys, ct);
        var itemByKey = items.ToDictionary(i => new PriceKey(i.ItemId, i.VariantId));
        var prices = await _pricing.ResolveManyAsync(tenant with { BranchId = branchId }, keys, ct);
        var rows = new List<OrderRowWrite>();

        foreach (var key in keys)
        {
            if (!itemByKey.TryGetValue(key, out var item) || !item.IsActive)
            {
                throw new NotFoundException($"Item {key.ItemId}");
            }

            prices.TryGetValue(key, out var price);
            var rate = Money.Rate(rates.GetValueOrDefault(key) ?? price?.SellingPrice ?? throw new ValidationException("rate", $"{item.Name}: enter a price"));
            var quantity = quantities[key];
            var amount = Money.Round(quantity * rate);
            var lineTax = Money.Tax(amount, item.TaxPercentage);

            rows.Add(new OrderRowWrite
            {
                ItemId = key.ItemId,
                VariantId = key.VariantId,
                ItemName = item.Name,
                ItemNameBn = item.NameBn,
                VariantName = item.VariantName,
                VariantNameBn = item.VariantNameBn,
                ImageUrl = item.ImageUrl,
                Quantity = quantity,
                Rate = rate,
                Mrp = Math.Max(price?.Mrp ?? rate, rate),
                LineAmount = amount,
                DiscountAmount = 0m,
                TaxPercentage = item.TaxPercentage,
                TaxAmount = lineTax,
                LineTotal = amount + lineTax,
            });
        }

        return rows;
    }

    private async Task<decimal> CouponDiscountAsync(TenantContext tenant, int? couponId, decimal subTotal, CancellationToken ct)
    {
        if (couponId is null)
        {
            return 0m;
        }

        var coupon = await _coupons.GetAsync(tenant.AccountId, couponId.Value, ct);

        return coupon is null || subTotal < coupon.MinOrderAmount ? 0m : Money.Discount(coupon.DiscountType, coupon.DiscountValue, subTotal, coupon.MaxDiscountAmount);
    }

    private static string Clip(string remark) => remark.Length > 250 ? remark[..250] : remark;

    private static string Qty(decimal q) => q == Math.Truncate(q) ? q.ToString("0") : q.ToString("0.##");

    internal async Task AdvanceAsync(TenantContext tenant, OrderState state, byte target, string? remarks, CancellationToken ct, bool cashCollected = true, decimal? amountPaid = null)
    {
        byte[] path = [OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.OutForDelivery, OrderStatus.Delivered, OrderStatus.Completed];
        var from = Array.IndexOf(path, state.Status);
        var to = Array.IndexOf(path, target);

        if (from < 0 || to <= from)
        {
            throw new ConflictException($"An order that is {OrderStatus.ToName(state.Status)} cannot move to {OrderStatus.ToName(target)}");
        }

        var current = state.Status;

        for (var i = from + 1; i <= to; i++)
        {
            var next = path[i];

            if (!OrderStatus.CanTransition(current, next))
            {
                throw new ConflictException($"An order that is {OrderStatus.ToName(current)} cannot move to {OrderStatus.ToName(next)}");
            }

            await _orders.SetStatusAsync(tenant.AccountId, state.HeaderId, next, tenant.UserId, ct);
            await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, state.HeaderId, current, next, i == to ? remarks : null, tenant.UserId, ct);

            if (next == OrderStatus.Confirmed && await _deliveries.GetStateForOrderAsync(tenant.AccountId, state.HeaderId, ct) is null)
            {
                await _deliveries.InsertAsync(tenant.AccountId, state.BranchId, state.HeaderId, state.CustomerId, tenant.UserId, ct);
            }

            if (next == OrderStatus.Delivered)
            {
                var now = _clock.GetUtcNow().UtcDateTime;
                await _orders.SetDeliveredAsync(tenant.AccountId, state.HeaderId, now, ct);

                var collectNow = amountPaid.HasValue ? amountPaid.Value > 0 : cashCollected;

                if (collectNow && state.PaymentMethod == PaymentMethod.CashOnDelivery && PaymentStatus.IsOwed(state.PaymentStatus) && tenant.HasPermission(CommercePermissions.PaymentConfirm))
                {
                    await RecordCashAsync(tenant, state, now, ct, amountPaid);
                }
            }

            current = next;
        }
    }

    internal async Task RecordCashAsync(TenantContext tenant, OrderState state, DateTime now, CancellationToken ct, decimal? amount = null)
    {
        var payment = await _payments.GetForOrderAsync(tenant.AccountId, state.HeaderId, ct) ?? throw new NotFoundException("Payment");
        var owed = payment.Amount - payment.PaidAmount;

        if (owed <= 0)
        {
            return;
        }

        var received = Money.Round(amount ?? owed);

        if (received <= 0 || received > owed)
        {
            throw new ValidationException("amount", $"Enter an amount between 0 and {owed:0.##}");
        }

        var paid = payment.PaidAmount + received;
        var status = paid >= payment.Amount ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;

        await _payments.InsertTransactionAsync(new PaymentTransactionWrite(payment.PaymentId, tenant.AccountId, state.BranchId, PaymentTransactionType.Charge, received, PaymentTransactionStatus.Succeeded, PaymentProviders.Cash, $"cash-{payment.PaymentId}-{now.Ticks}", null), tenant.UserId, ct);
        await _payments.SetStatusAsync(tenant.AccountId, payment.PaymentId, status, paid, status == PaymentStatus.Paid ? now : null, tenant.UserId, ct);
        await _orders.SetPaymentStatusAsync(tenant.AccountId, state.HeaderId, status, tenant.UserId, ct);
        await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, state.HeaderId, state.Status, state.Status, $"Paid: {received:0.##}" + (status == PaymentStatus.Paid ? string.Empty : $" - {payment.Amount - paid:0.##} due"), tenant.UserId, ct);
    }

    private async Task CancelInsideAsync(TenantContext tenant, OrderState state, string reason, CancellationToken ct)
    {
        await using var scope = await _unitOfWork.BeginAsync(ct);

        var returnHeaderId = 0;

        if (OrderStatus.HoldsStock(state.Status) && state.InventoryHeaderId is not null)
        {
            var lines = await _orders.GetLinesAsync(tenant.AccountId, state.HeaderId, ct);

            var posted = await _inventory.PostAsync(tenant, new InventoryHeaderWrite
            {
                BranchId = state.BranchId,
                WarehouseId = state.WarehouseId,
                TransactionType = InventoryTransactionType.SalesReturn,
                ReferenceNo = state.OrderNo,
                SourceDocumentType = "OrderCancel",
                SourceHeaderId = state.HeaderId,
                Reason = reason,
            }, lines.Select(l => new InventoryLine(l.ItemId, l.VariantId, l.Quantity, l.Rate)).ToList(), ct);

            returnHeaderId = posted.HeaderId;
        }

        await _orders.SetCancelledAsync(tenant.AccountId, state.HeaderId, reason, returnHeaderId, tenant.UserId, ct);
        await _orders.InsertHistoryAsync(tenant.AccountId, state.BranchId, state.HeaderId, state.Status, OrderStatus.Cancelled, reason, tenant.UserId, ct);

        var delivery = await _deliveries.GetStateForOrderAsync(tenant.AccountId, state.HeaderId, ct);

        if (delivery is not null && delivery.Status is not (DeliveryStatus.Delivered or DeliveryStatus.Returned) && DeliveryStatus.CanTransition(delivery.Status, DeliveryStatus.Failed))
        {
            await _deliveries.SetStatusAsync(tenant.AccountId, delivery.DeliveryId, DeliveryStatus.Failed, null, tenant.UserId, ct);
            await _deliveries.InsertHistoryAsync(tenant.AccountId, state.BranchId, delivery.DeliveryId, delivery.Status, DeliveryStatus.Failed, "Order cancelled", tenant.UserId, ct);
        }

        if (state.PaymentStatus == PaymentStatus.Paid)
        {
            var payment = await _payments.GetForOrderAsync(tenant.AccountId, state.HeaderId, ct);

            if (payment is not null)
            {
                var now = _clock.GetUtcNow().UtcDateTime;
                await _payments.InsertTransactionAsync(new PaymentTransactionWrite(payment.PaymentId, tenant.AccountId, state.BranchId, PaymentTransactionType.Refund, payment.PaidAmount, PaymentTransactionStatus.Succeeded, payment.Provider, $"refund-{payment.PaymentId}-{now.Ticks}", null), tenant.UserId, ct);
                await _payments.SetStatusAsync(tenant.AccountId, payment.PaymentId, PaymentStatus.Refunded, payment.PaidAmount, null, tenant.UserId, ct);
                await _orders.SetPaymentStatusAsync(tenant.AccountId, state.HeaderId, PaymentStatus.Refunded, tenant.UserId, ct);
            }
        }

        await scope.CommitAsync(ct);

        _logger.LogInformation("Order {OrderNo} cancelled: {Reason}", state.OrderNo, reason);
    }

    private async Task<OrderState> StaffStateAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var state = await _orders.GetStateAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Order");

        return tenant.CanAccessBranch(state.BranchId) ? state : throw new NotFoundException("Order");
    }

    private async Task EnsureCanSeeAsync(TenantContext tenant, int customerId, int branchId, CancellationToken ct)
    {
        if (tenant.HasPermission(CommercePermissions.OrderRead) && tenant.CanAccessBranch(branchId))
        {
            return;
        }

        var me = await _customers.MeAsync(tenant, ct);

        if (me.CustomerId != customerId)
        {
            throw new NotFoundException("Order");
        }
    }

    private async Task<AddressResponse> ShippingAddressAsync(TenantContext tenant, CustomerResponse customer, CheckoutRequest request, CancellationToken ct)
    {
        if (request.Address is not null)
        {
            return await _customers.AddAddressAsync(tenant, customer, request.Address, ct);
        }

        var addresses = await _customers.MyAddressesAsync(tenant, ct);

        if (request.AddressId is { } id)
        {
            return addresses.FirstOrDefault(a => a.AddressId == id) ?? throw new NotFoundException("Address");
        }

        return addresses.FirstOrDefault(a => a.IsDefaultShipping) ?? addresses.FirstOrDefault()
               ?? throw new ValidationException("Add a delivery address to continue");
    }

    private static byte ParsePaymentMethod(string? method) => method?.Trim().ToLowerInvariant() switch
    {
        null or "" or "cashondelivery" or "cod" or "cash" => PaymentMethod.CashOnDelivery,
        "online" => PaymentMethod.Online,
        _ => throw new ValidationException($"Unknown payment method '{method}'"),
    };
}
