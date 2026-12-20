using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _db;

    public PaymentRepository(AppDbContext db) => _db = db;

    public async Task<int> InsertAsync(int accountId, PaymentWrite write, int actingUserId, CancellationToken ct)
    {
        var payment = new Payment
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            OrderHeaderId = write.OrderHeaderId,
            CustomerId = write.CustomerId,
            Method = write.Method,
            Provider = write.Provider,
            Amount = write.Amount,
            Status = PaymentStatus.Pending,
            ProviderReference = write.ProviderReference,
            CreatedBy = actingUserId,
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return payment.PaymentId;
    }

    public Task<PaymentState?> GetForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct) =>
        (from p in _db.Payments.AsNoTracking()
         where p.AccountId == accountId && p.OrderHeaderId == orderHeaderId
         orderby p.PaymentId descending
         select new PaymentState(p.PaymentId, p.AccountId, p.BranchId, p.OrderHeaderId, p.CustomerId, p.Method, p.Provider, p.Amount, p.PaidAmount, p.Status, p.ProviderReference)).FirstOrDefaultAsync(ct);

    public Task<PaymentState?> GetByReferenceAsync(string provider, string providerReference, CancellationToken ct) =>
        (from p in _db.Payments.AsNoTracking()
         where p.Provider == provider && p.ProviderReference == providerReference
         select new PaymentState(p.PaymentId, p.AccountId, p.BranchId, p.OrderHeaderId, p.CustomerId, p.Method, p.Provider, p.Amount, p.PaidAmount, p.Status, p.ProviderReference)).FirstOrDefaultAsync(ct);

    public Task SetReferenceAsync(int accountId, int paymentId, string providerReference, CancellationToken ct) =>
        (from p in _db.Payments where p.AccountId == accountId && p.PaymentId == paymentId select p)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ProviderReference, providerReference).SetProperty(p => p.UpdatedAt, DateTime.UtcNow), ct);

    public Task SetAmountAsync(int accountId, int paymentId, decimal amount, CancellationToken ct) =>
        (from p in _db.Payments where p.AccountId == accountId && p.PaymentId == paymentId select p)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Amount, amount).SetProperty(p => p.UpdatedAt, DateTime.UtcNow), ct);

    public Task<bool> TransactionExistsAsync(string provider, string providerTransactionId, CancellationToken ct) =>
        (from t in _db.PaymentTransactions.AsNoTracking()
         where t.Provider == provider && t.ProviderTransactionId == providerTransactionId
         select t.TransactionId).AnyAsync(ct);

    public async Task InsertTransactionAsync(PaymentTransactionWrite write, int actingUserId, CancellationToken ct)
    {
        _db.PaymentTransactions.Add(new PaymentTransaction
        {
            PaymentId = write.PaymentId,
            AccountId = write.AccountId,
            BranchId = write.BranchId,
            Type = write.Type,
            Amount = write.Amount,
            Status = write.Status,
            Provider = write.Provider,
            ProviderTransactionId = write.ProviderTransactionId,
            Payload = write.Payload,
            CreatedBy = actingUserId,
        });

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public Task SetStatusAsync(int accountId, int paymentId, byte status, decimal paidAmount, DateTime? paidAt, int actingUserId, CancellationToken ct)
    {
        var refunded = status is PaymentStatus.Refunded or PaymentStatus.PartiallyRefunded;

        return (from p in _db.Payments where p.AccountId == accountId && p.PaymentId == paymentId select p)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, status)
                .SetProperty(p => p.PaidAmount, p => refunded ? p.PaidAmount : paidAmount)
                .SetProperty(p => p.RefundedAmount, p => refunded ? paidAmount : p.RefundedAmount)
                .SetProperty(p => p.PaidAt, p => paidAt ?? p.PaidAt)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow)
                .SetProperty(p => p.UpdatedBy, (int?)actingUserId), ct);
    }

    public Task<PaymentResponse?> GetAsync(int accountId, int paymentId, CancellationToken ct) =>
        Named(Payments(accountId).FirstOrDefaultAsync(p => p.PaymentId == paymentId, ct));

    public Task<PaymentResponse?> GetResponseForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct) =>
        Named(Payments(accountId).Where(p => p.OrderHeaderId == orderHeaderId).OrderByDescending(p => p.PaymentId).FirstOrDefaultAsync(ct));

    private static async Task<PaymentResponse?> Named(Task<PaymentResponse?> pending)
    {
        var payment = await pending;

        return payment is null ? null : payment with { MethodName = PaymentMethod.ToName(payment.Method), StatusName = PaymentStatus.ToName(payment.Status) };
    }

    private IQueryable<PaymentResponse> Payments(int accountId) =>
        from p in _db.Payments.AsNoTracking()
        where p.AccountId == accountId
        select new PaymentResponse
        {
            PaymentId = p.PaymentId,
            OrderHeaderId = p.OrderHeaderId,
            Method = p.Method,
            Provider = p.Provider,
            Amount = p.Amount,
            PaidAmount = p.PaidAmount,
            RefundedAmount = p.RefundedAmount,
            Status = p.Status,
            ProviderReference = p.ProviderReference,
            PaidAt = p.PaidAt,
        };
}

public sealed class DeliveryRepository : IDeliveryRepository
{
    private readonly AppDbContext _db;

    public DeliveryRepository(AppDbContext db) => _db = db;

    public async Task<int> InsertAsync(int accountId, int branchId, int orderHeaderId, int customerId, int actingUserId, CancellationToken ct)
    {
        var delivery = new Delivery
        {
            AccountId = accountId,
            BranchId = branchId,
            OrderHeaderId = orderHeaderId,
            CustomerId = customerId,
            Status = DeliveryStatus.Pending,
            CreatedBy = actingUserId,
        };

        _db.Deliveries.Add(delivery);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        await InsertHistoryAsync(accountId, branchId, delivery.DeliveryId, 0, DeliveryStatus.Pending, "Order confirmed", actingUserId, ct);

        return delivery.DeliveryId;
    }

    public Task<DeliveryState?> GetStateAsync(int accountId, int deliveryId, CancellationToken ct) =>
        (from d in _db.Deliveries.AsNoTracking()
         where d.AccountId == accountId && d.DeliveryId == deliveryId
         select new DeliveryState(d.DeliveryId, d.BranchId, d.OrderHeaderId, d.CustomerId, d.Status)).FirstOrDefaultAsync(ct);

    public Task<DeliveryState?> GetStateForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct) =>
        (from d in _db.Deliveries.AsNoTracking()
         where d.AccountId == accountId && d.OrderHeaderId == orderHeaderId
         orderby d.DeliveryId descending
         select new DeliveryState(d.DeliveryId, d.BranchId, d.OrderHeaderId, d.CustomerId, d.Status)).FirstOrDefaultAsync(ct);

    public Task AssignAsync(int accountId, int deliveryId, AssignDeliveryRequest request, int actingUserId, CancellationToken ct) =>
        (from d in _db.Deliveries where d.AccountId == accountId && d.DeliveryId == deliveryId select d)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.CourierName, d => request.CourierName ?? d.CourierName)
                .SetProperty(d => d.RiderName, d => request.RiderName ?? d.RiderName)
                .SetProperty(d => d.RiderPhone, d => request.RiderPhone ?? d.RiderPhone)
                .SetProperty(d => d.TrackingNo, d => request.TrackingNo ?? d.TrackingNo)
                .SetProperty(d => d.ExpectedAt, d => request.ExpectedAt ?? d.ExpectedAt)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow)
                .SetProperty(d => d.UpdatedBy, (int?)actingUserId), ct);

    public Task SetStatusAsync(int accountId, int deliveryId, byte status, DateTime? deliveredAt, int actingUserId, CancellationToken ct) =>
        (from d in _db.Deliveries where d.AccountId == accountId && d.DeliveryId == deliveryId select d)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, status)
                .SetProperty(d => d.DeliveredAt, d => deliveredAt ?? d.DeliveredAt)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow)
                .SetProperty(d => d.UpdatedBy, (int?)actingUserId), ct);

    public async Task InsertHistoryAsync(int accountId, int branchId, int deliveryId, byte fromStatus, byte toStatus, string? remarks, int actingUserId, CancellationToken ct)
    {
        _db.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = deliveryId,
            AccountId = accountId,
            BranchId = branchId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Remarks = remarks,
            CreatedBy = actingUserId,
        });

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task<DeliveryResponse?> GetAsync(int accountId, int deliveryId, CancellationToken ct) =>
        await WithHistoryAsync(accountId, await Deliveries(accountId).FirstOrDefaultAsync(d => d.DeliveryId == deliveryId, ct), ct);

    public async Task<DeliveryResponse?> GetForOrderAsync(int accountId, int orderHeaderId, CancellationToken ct) =>
        await WithHistoryAsync(accountId, await Deliveries(accountId).Where(d => d.OrderHeaderId == orderHeaderId).OrderByDescending(d => d.DeliveryId).FirstOrDefaultAsync(ct), ct);

    public async Task<PagedResult<DeliveryResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, byte? status, PageQuery query, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();

        var rows =
            from d in Deliveries(accountId)
            where allowed == null || allowed.Contains(d.BranchId)
            where status == null || d.Status == status
            orderby d.DeliveryId descending
            select d;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);
        var named = items.Select(d => d with { StatusName = DeliveryStatus.ToName(d.Status) }).ToList();

        return PagedResult<DeliveryResponse>.Create(named, total, query.SafePageNumber, query.SafePageSize);
    }

    private async Task<DeliveryResponse?> WithHistoryAsync(int accountId, DeliveryResponse? delivery, CancellationToken ct)
    {
        if (delivery is null)
        {
            return null;
        }

        var history = await (
            from h in _db.DeliveryStatusHistories.AsNoTracking()
            where h.AccountId == accountId && h.DeliveryId == delivery.DeliveryId
            orderby h.CreatedAt, h.HistoryId
            select new DeliveryStatusHistoryResponse { FromStatus = h.FromStatus, ToStatus = h.ToStatus, Remarks = h.Remarks, At = h.CreatedAt }).ToListAsync(ct);

        return delivery with
        {
            StatusName = DeliveryStatus.ToName(delivery.Status),
            History = history.Select(h => h with { ToStatusName = DeliveryStatus.ToName(h.ToStatus) }).ToList(),
        };
    }

    private IQueryable<DeliveryResponse> Deliveries(int accountId) =>
        from d in _db.Deliveries.AsNoTracking()
        join o in _db.OrderHeaders.AsNoTracking() on new { d.AccountId, HeaderId = d.OrderHeaderId } equals new { o.AccountId, o.HeaderId }
        where d.AccountId == accountId
        select new DeliveryResponse
        {
            DeliveryId = d.DeliveryId,
            OrderHeaderId = d.OrderHeaderId,
            BranchId = d.BranchId,
            OrderNo = o.OrderNo,
            Status = d.Status,
            CourierName = d.CourierName,
            RiderName = d.RiderName,
            RiderPhone = d.RiderPhone,
            TrackingNo = d.TrackingNo,
            ExpectedAt = d.ExpectedAt,
            DeliveredAt = d.DeliveredAt,
            ShippingCity = o.ShippingCity,
            CustomerName = o.ShippingName,
        };
}
