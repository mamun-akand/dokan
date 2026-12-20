using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _payments;
    private readonly IOrderRepository _orders;
    private readonly CustomerService _customers;
    private readonly OrderService _orderService;
    private readonly IReadOnlyDictionary<string, IPaymentProvider> _providers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IPaymentRepository payments, IOrderRepository orders, CustomerService customers, OrderService orderService, IEnumerable<IPaymentProvider> providers, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<PaymentService> logger)
    {
        _payments = payments;
        _orders = orders;
        _customers = customers;
        _orderService = orderService;
        _providers = providers.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PaymentResponse> GetForOrderAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct)
    {
        _ = await _orderService.GetAsync(tenant, orderHeaderId, ct);

        return await _payments.GetResponseForOrderAsync(tenant.AccountId, orderHeaderId, ct) ?? throw new NotFoundException("Payment");
    }

    public async Task<InitiatePaymentResponse> InitiateAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct)
    {
        var me = await _customers.MeAsync(tenant, ct);
        var payment = await _payments.GetForOrderAsync(tenant.AccountId, orderHeaderId, ct) ?? throw new NotFoundException("Payment");

        if (payment.CustomerId != me.CustomerId)
        {
            throw new NotFoundException("Payment");
        }

        if (payment.Method != PaymentMethod.Online || payment.Status == PaymentStatus.Paid)
        {
            throw new ConflictException("This order does not need an online payment");
        }

        var provider = ProviderNamed(payment.Provider);
        var initiation = await provider.InitiateAsync(payment, ct);
        await _payments.SetReferenceAsync(tenant.AccountId, payment.PaymentId, initiation.ProviderReference, ct);

        return new InitiatePaymentResponse { PaymentId = payment.PaymentId, Provider = provider.Name, ProviderReference = initiation.ProviderReference, RedirectUrl = initiation.RedirectUrl };
    }

    public async Task<PaymentResponse> ConfirmCashAsync(TenantContext tenant, int orderHeaderId, CashPaymentRequest request, CancellationToken ct)
    {
        var state = await _orders.GetStateAsync(tenant.AccountId, orderHeaderId, ct) ?? throw new NotFoundException("Order");

        if (!tenant.CanAccessBranch(state.BranchId))
        {
            throw new NotFoundException("Order");
        }

        if (state.PaymentMethod != PaymentMethod.CashOnDelivery)
        {
            throw new ConflictException("This order is paid online");
        }

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await _orderService.RecordCashAsync(tenant, state, _clock.GetUtcNow().UtcDateTime, ct, request.Amount);
        await scope.CommitAsync(ct);

        return (await _payments.GetResponseForOrderAsync(tenant.AccountId, orderHeaderId, ct))!;
    }

    public async Task<bool> HandleCallbackAsync(string providerName, ProviderCallbackRequest callback, CancellationToken ct)
    {
        var provider = ProviderNamed(providerName);

        if (!provider.VerifySignature(callback))
        {
            _logger.LogWarning("Rejected {Provider} callback for {Reference}: bad signature", provider.Name, callback.ProviderReference);
            throw new UnauthorizedException("Invalid signature");
        }

        if (await _payments.TransactionExistsAsync(provider.Name, callback.TransactionId, ct))
        {
            return false;
        }

        var payment = await _payments.GetByReferenceAsync(provider.Name, callback.ProviderReference, ct) ?? throw new NotFoundException("Payment");
        var succeeded = string.Equals(callback.Status, "success", StringComparison.OrdinalIgnoreCase);
        var now = _clock.GetUtcNow().UtcDateTime;

        await using var scope = await _unitOfWork.BeginAsync(ct);

        await _payments.InsertTransactionAsync(new PaymentTransactionWrite(payment.PaymentId, payment.AccountId, payment.BranchId, PaymentTransactionType.Charge, callback.Amount, succeeded ? PaymentTransactionStatus.Succeeded : PaymentTransactionStatus.Failed, provider.Name, callback.TransactionId, System.Text.Json.JsonSerializer.Serialize(callback)), 0, ct);

        if (succeeded && payment.Status != PaymentStatus.Paid && callback.Amount >= payment.Amount)
        {
            await _payments.SetStatusAsync(payment.AccountId, payment.PaymentId, PaymentStatus.Paid, callback.Amount, now, 0, ct);
            await _orders.SetPaymentStatusAsync(payment.AccountId, payment.OrderHeaderId, PaymentStatus.Paid, 0, ct);
        }
        else if (!succeeded && payment.Status == PaymentStatus.Pending)
        {
            await _payments.SetStatusAsync(payment.AccountId, payment.PaymentId, PaymentStatus.Failed, 0m, null, 0, ct);
            await _orders.SetPaymentStatusAsync(payment.AccountId, payment.OrderHeaderId, PaymentStatus.Failed, 0, ct);
        }

        await scope.CommitAsync(ct);

        return true;
    }

    private IPaymentProvider ProviderNamed(string name) =>
        _providers.TryGetValue(name, out var provider) ? provider : throw new NotFoundException("Payment provider");
}

public sealed class DeliveryService : IDeliveryService
{
    private readonly IDeliveryRepository _deliveries;
    private readonly IOrderRepository _orders;
    private readonly OrderService _orderService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public DeliveryService(IDeliveryRepository deliveries, IOrderRepository orders, OrderService orderService, IUnitOfWork unitOfWork, TimeProvider clock)
    {
        _deliveries = deliveries;
        _orders = orders;
        _orderService = orderService;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<DeliveryResponse> GetAsync(TenantContext tenant, int deliveryId, CancellationToken ct)
    {
        var delivery = await _deliveries.GetAsync(tenant.AccountId, deliveryId, ct) ?? throw new NotFoundException("Delivery");
        _ = await _orderService.GetAsync(tenant, delivery.OrderHeaderId, ct);

        return delivery;
    }

    public async Task<DeliveryResponse> GetForOrderAsync(TenantContext tenant, int orderHeaderId, CancellationToken ct)
    {
        _ = await _orderService.GetAsync(tenant, orderHeaderId, ct);

        return await _deliveries.GetForOrderAsync(tenant.AccountId, orderHeaderId, ct) ?? throw new NotFoundException("Delivery");
    }

    public Task<PagedResult<DeliveryResponse>> SearchAsync(TenantContext tenant, byte? status, PageQuery query, CancellationToken ct) =>
        _deliveries.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, status, query, ct);

    public async Task<DeliveryResponse> AssignAsync(TenantContext tenant, int deliveryId, AssignDeliveryRequest request, CancellationToken ct)
    {
        var state = await StateAsync(tenant, deliveryId, ct);

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await _deliveries.AssignAsync(tenant.AccountId, deliveryId, request, tenant.UserId, ct);

        if (state.Status == DeliveryStatus.Pending)
        {
            await MoveAsync(tenant, state, DeliveryStatus.Assigned, null, ct);
        }

        await scope.CommitAsync(ct);

        return (await _deliveries.GetAsync(tenant.AccountId, deliveryId, ct))!;
    }

    public async Task<DeliveryResponse> UpdateStatusAsync(TenantContext tenant, int deliveryId, UpdateDeliveryStatusRequest request, CancellationToken ct)
    {
        var target = DeliveryStatus.Parse(request.Status) ?? throw new ValidationException($"Unknown status '{request.Status}'");
        var state = await StateAsync(tenant, deliveryId, ct);
        var orderBefore = await _orders.GetStateAsync(tenant.AccountId, state.OrderHeaderId, ct);

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await MoveAsync(tenant, state, target, request.Remarks, ct);
        await scope.CommitAsync(ct);

        var orderTarget = OrderTargetOf(target);

        if (orderBefore is not null && orderTarget != 0 && orderBefore.Status < orderTarget && orderBefore.Status != OrderStatus.Cancelled)
        {
            _orderService.QueueInvoiceIfLeaving(tenant, orderBefore, orderTarget);
            await _orderService.TellCustomerAsync(tenant, state.OrderHeaderId, ct);
        }

        return (await _deliveries.GetAsync(tenant.AccountId, deliveryId, ct))!;
    }

    private static byte OrderTargetOf(byte deliveryTarget) => deliveryTarget switch
    {
        DeliveryStatus.PickedUp => OrderStatus.Shipped,
        DeliveryStatus.OutForDelivery => OrderStatus.OutForDelivery,
        DeliveryStatus.Delivered => OrderStatus.Delivered,
        _ => (byte)0,
    };

    private async Task MoveAsync(TenantContext tenant, DeliveryState state, byte target, string? remarks, CancellationToken ct)
    {
        if (!DeliveryStatus.CanTransition(state.Status, target))
        {
            throw new ConflictException($"A delivery that is {DeliveryStatus.ToName(state.Status)} cannot move to {DeliveryStatus.ToName(target)}");
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        await _deliveries.SetStatusAsync(tenant.AccountId, state.DeliveryId, target, target == DeliveryStatus.Delivered ? now : null, tenant.UserId, ct);
        await _deliveries.InsertHistoryAsync(tenant.AccountId, state.BranchId, state.DeliveryId, state.Status, target, remarks, tenant.UserId, ct);

        var orderTarget = OrderTargetOf(target);

        if (orderTarget == 0)
        {
            return;
        }

        var order = await _orders.GetStateAsync(tenant.AccountId, state.OrderHeaderId, ct) ?? throw new NotFoundException("Order");

        if (order.Status < orderTarget && order.Status != OrderStatus.Cancelled)
        {
            await _orderService.AdvanceAsync(tenant, order, orderTarget, remarks, ct);
        }
    }

    private async Task<DeliveryState> StateAsync(TenantContext tenant, int deliveryId, CancellationToken ct)
    {
        var state = await _deliveries.GetStateAsync(tenant.AccountId, deliveryId, ct) ?? throw new NotFoundException("Delivery");

        return tenant.CanAccessBranch(state.BranchId) ? state : throw new NotFoundException("Delivery");
    }
}

public sealed class ReportService : IReportService
{
    private readonly IReportRepository _reports;
    private readonly IStockRepository _stock;
    private readonly TimeProvider _clock;

    public ReportService(IReportRepository reports, IStockRepository stock, TimeProvider clock)
    {
        _reports = reports;
        _stock = stock;
        _clock = clock;
    }

    public Task<SalesSummaryResponse> SalesSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct)
    {
        var (from, to) = Window(range);
        return _reports.SalesSummaryAsync(tenant.AccountId, Scope(tenant), Branch(tenant, range), from, to, ct);
    }

    public Task<IReadOnlyList<SalesByBranchRow>> SalesByBranchAsync(TenantContext tenant, ReportRange range, CancellationToken ct)
    {
        var (from, to) = Window(range);
        return _reports.SalesByBranchAsync(tenant.AccountId, Scope(tenant), from, to, ct);
    }

    public Task<IReadOnlyList<TopItemRow>> TopItemsAsync(TenantContext tenant, ReportRange range, int take, CancellationToken ct)
    {
        var (from, to) = Window(range);
        return _reports.TopItemsAsync(tenant.AccountId, Scope(tenant), Branch(tenant, range), from, to, Math.Clamp(take, 1, 50), ct);
    }

    public Task<PagedResult<StockResponse>> CurrentStockAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct) =>
        _stock.SearchAsync(tenant.AccountId, Scope(tenant), warehouseId, null, false, query, ct);

    public Task<PagedResult<StockResponse>> LowStockAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct) =>
        _stock.SearchAsync(tenant.AccountId, Scope(tenant), warehouseId, null, true, query, ct);

    public Task<PurchaseSummaryResponse> PurchaseSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct)
    {
        var (from, to) = Window(range);
        return _reports.PurchaseSummaryAsync(tenant.AccountId, Scope(tenant), Branch(tenant, range), from, to, ct);
    }

    public Task<OrderSummaryResponse> OrderSummaryAsync(TenantContext tenant, ReportRange range, CancellationToken ct) =>
        _reports.OrderSummaryAsync(tenant.AccountId, Scope(tenant), Branch(tenant, range), _clock.GetUtcNow().UtcDateTime.Date, ct);

    public Task<IReadOnlyList<CustomerSummaryRow>> CustomerSummaryAsync(TenantContext tenant, ReportRange range, int take, CancellationToken ct)
    {
        var (from, to) = Window(range);
        return _reports.CustomerSummaryAsync(tenant.AccountId, Scope(tenant), Branch(tenant, range), from, to, Math.Clamp(take, 1, 50), ct);
    }

    private (DateTime From, DateTime To) Window(ReportRange range)
    {
        var today = _clock.GetUtcNow().UtcDateTime.Date;
        var to = (range.To ?? today).Date.AddDays(1);
        var from = (range.From ?? to.AddDays(-30)).Date;

        return from < to ? (from, to) : throw new ValidationException("From must be before To");
    }

    private static IReadOnlySet<int>? Scope(TenantContext tenant) => tenant.HasAllBranches ? null : tenant.AllowedBranchIds;

    private static int? Branch(TenantContext tenant, ReportRange range)
    {
        if (range.BranchId is { } branchId && !tenant.CanAccessBranch(branchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return range.BranchId;
    }
}
