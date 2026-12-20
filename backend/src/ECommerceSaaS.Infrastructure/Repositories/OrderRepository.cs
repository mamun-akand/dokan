using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;
    private readonly IPaymentRepository _payments;
    private readonly IDeliveryRepository _deliveries;

    public OrderRepository(AppDbContext db, IPaymentRepository payments, IDeliveryRepository deliveries)
    {
        _db = db;
        _payments = payments;
        _deliveries = deliveries;
    }

    public async Task<int> InsertAsync(int accountId, OrderHeaderWrite header, IReadOnlyList<OrderRowWrite> rows, int actingUserId, CancellationToken ct)
    {
        var entity = new OrderHeader
        {
            AccountId = accountId,
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            CustomerId = header.CustomerId,
            OrderNo = header.OrderNo,
            OrderDate = DateTime.UtcNow,
            Status = header.Status,
            SubTotal = header.SubTotal,
            DiscountAmount = header.DiscountAmount,
            CouponId = header.CouponId,
            CouponCode = header.CouponCode,
            TaxAmount = header.TaxAmount,
            DeliveryCharge = header.DeliveryCharge,
            TotalAmount = header.TotalAmount,
            PaymentMethod = header.PaymentMethod,
            PaymentStatus = PaymentStatus.Pending,
            ShippingName = header.ShippingName,
            ShippingPhone = header.ShippingPhone,
            ShippingAddressLine1 = header.ShippingAddressLine1,
            ShippingAddressLine2 = header.ShippingAddressLine2,
            ShippingArea = header.ShippingArea,
            ShippingCity = header.ShippingCity,
            ShippingPostalCode = header.ShippingPostalCode,
            Notes = header.Notes,
            Channel = header.Channel,
            CreatedBy = actingUserId,
        };

        _db.OrderHeaders.Add(entity);
        await _db.SaveChangesAsync(ct);

        _db.OrderRows.AddRange(rows.Select(r => new OrderRow
        {
            HeaderId = entity.HeaderId,
            AccountId = accountId,
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            ItemId = r.ItemId,
            VariantId = r.VariantId,
            ItemName = r.ItemName,
            ItemNameBn = r.ItemNameBn,
            VariantName = r.VariantName,
            VariantNameBn = r.VariantNameBn,
            ImageUrl = r.ImageUrl,
            Quantity = r.Quantity,
            Rate = r.Rate,
            Mrp = r.Mrp,
            LineAmount = r.LineAmount,
            DiscountAmount = r.DiscountAmount,
            PromotionId = r.PromotionId,
            TaxPercentage = r.TaxPercentage,
            TaxAmount = r.TaxAmount,
            LineTotal = r.LineTotal,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return entity.HeaderId;
    }

    public async Task InsertHistoryAsync(int accountId, int branchId, int headerId, byte fromStatus, byte toStatus, string? remarks, int actingUserId, CancellationToken ct)
    {
        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            HeaderId = headerId,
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

    public Task<OrderState?> GetStateAsync(int accountId, int headerId, CancellationToken ct) =>
        (from o in _db.OrderHeaders.AsNoTracking()
         where o.AccountId == accountId && o.HeaderId == headerId && !o.IsDeleted
         select new OrderState(o.HeaderId, o.BranchId, o.WarehouseId, o.CustomerId, o.OrderNo, o.Status, o.PaymentMethod, o.PaymentStatus, o.TotalAmount, o.InventoryHeaderId, o.CouponId, o.Channel, o.DiscountAmount)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<OrderLineState>> GetLinesAsync(int accountId, int headerId, CancellationToken ct) =>
        await (from r in _db.OrderRows.AsNoTracking()
               where r.AccountId == accountId && r.HeaderId == headerId
               select new OrderLineState(r.ItemId, r.VariantId, r.Quantity, r.Rate)).ToListAsync(ct);


    public async Task<IReadOnlyList<OrderRowState>> GetRowStatesAsync(int accountId, int headerId, CancellationToken ct) =>
        await (from r in _db.OrderRows.AsNoTracking()
               where r.AccountId == accountId && r.HeaderId == headerId
               orderby r.RowId
               select new OrderRowState(r.RowId, r.ItemId, r.VariantId, r.ItemName, r.ItemNameBn, r.Quantity, r.Rate, r.DiscountAmount, r.TaxPercentage)).ToListAsync(ct);

    public Task UpdateRowAsync(int accountId, long rowId, decimal quantity, decimal lineAmount, decimal discountAmount, decimal taxAmount, decimal lineTotal, CancellationToken ct) =>
        (from r in _db.OrderRows where r.AccountId == accountId && r.RowId == rowId select r)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Quantity, quantity)
                .SetProperty(r => r.LineAmount, lineAmount)
                .SetProperty(r => r.DiscountAmount, discountAmount)
                .SetProperty(r => r.TaxAmount, taxAmount)
                .SetProperty(r => r.LineTotal, lineTotal), ct);

    public Task DeleteRowAsync(int accountId, long rowId, CancellationToken ct) =>
        (from r in _db.OrderRows where r.AccountId == accountId && r.RowId == rowId select r).ExecuteDeleteAsync(ct);

    public async Task InsertRowsAsync(int accountId, int headerId, int branchId, int warehouseId, IReadOnlyList<OrderRowWrite> rows, int actingUserId, CancellationToken ct)
    {
        _db.OrderRows.AddRange(rows.Select(r => new OrderRow
        {
            HeaderId = headerId,
            AccountId = accountId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ItemId = r.ItemId,
            VariantId = r.VariantId,
            ItemName = r.ItemName,
            ItemNameBn = r.ItemNameBn,
            VariantName = r.VariantName,
            VariantNameBn = r.VariantNameBn,
            ImageUrl = r.ImageUrl,
            Quantity = r.Quantity,
            Rate = r.Rate,
            Mrp = r.Mrp,
            LineAmount = r.LineAmount,
            DiscountAmount = r.DiscountAmount,
            PromotionId = r.PromotionId,
            TaxPercentage = r.TaxPercentage,
            TaxAmount = r.TaxAmount,
            LineTotal = r.LineTotal,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public Task SetTotalsAsync(int accountId, int headerId, OrderTotals totals, int actingUserId, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.SubTotal, totals.SubTotal)
            .SetProperty(o => o.DiscountAmount, totals.DiscountAmount)
            .SetProperty(o => o.TaxAmount, totals.TaxAmount)
            .SetProperty(o => o.DeliveryCharge, totals.DeliveryCharge)
            .SetProperty(o => o.TotalAmount, totals.TotalAmount)
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct);

    public Task SetStatusAsync(int accountId, int headerId, byte status, int actingUserId, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status).SetProperty(o => o.UpdatedAt, DateTime.UtcNow).SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct);

    public Task SetInventoryHeaderAsync(int accountId, int headerId, int inventoryHeaderId, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s.SetProperty(o => o.InventoryHeaderId, inventoryHeaderId), ct);

    public Task SetCancelledAsync(int accountId, int headerId, string? reason, int returnInventoryHeaderId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return Orders(accountId, headerId).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.Status, OrderStatus.Cancelled)
            .SetProperty(o => o.CancelledAt, now)
            .SetProperty(o => o.CancelReason, reason)
            .SetProperty(o => o.ReturnInventoryHeaderId, returnInventoryHeaderId == 0 ? null : returnInventoryHeaderId)
            .SetProperty(o => o.UpdatedAt, now)
            .SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct);
    }

    public Task SetDeliveredAsync(int accountId, int headerId, DateTime at, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s.SetProperty(o => o.DeliveredAt, at), ct);

    public Task SetPaymentStatusAsync(int accountId, int headerId, byte paymentStatus, int actingUserId, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentStatus, paymentStatus).SetProperty(o => o.UpdatedAt, DateTime.UtcNow).SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct);

    public async Task<OrderResponse?> GetAsync(int accountId, int headerId, CancellationToken ct)
    {
        var order = await (
            from o in _db.OrderHeaders.AsNoTracking()
            join b in _db.Branches.AsNoTracking() on new { o.AccountId, o.BranchId } equals new { b.AccountId, b.BranchId }
            join c in _db.Customers.AsNoTracking() on new { o.AccountId, o.CustomerId } equals new { c.AccountId, c.CustomerId }
            where o.AccountId == accountId && o.HeaderId == headerId && !o.IsDeleted
            select new OrderResponse
            {
                HeaderId = o.HeaderId,
                OrderNo = o.OrderNo,
                OrderDate = o.OrderDate,
                Status = o.Status,
                BranchId = o.BranchId,
                BranchName = b.Name,
                BranchNameBn = b.NameBn,
                CustomerId = o.CustomerId,
                CustomerName = c.Name,
                CustomerPhone = c.Phone,
                SubTotal = o.SubTotal,
                DiscountAmount = o.DiscountAmount,
                CouponCode = o.CouponCode,
                TaxAmount = o.TaxAmount,
                DeliveryCharge = o.DeliveryCharge,
                TotalAmount = o.TotalAmount,
                PaymentMethod = o.PaymentMethod,
                PaymentStatus = o.PaymentStatus,
                Shipping = new ShippingResponse
                {
                    Name = o.ShippingName,
                    Phone = o.ShippingPhone,
                    AddressLine1 = o.ShippingAddressLine1,
                    AddressLine2 = o.ShippingAddressLine2,
                    Area = o.ShippingArea,
                    City = o.ShippingCity,
                    PostalCode = o.ShippingPostalCode,
                },
                Notes = o.Notes,
                CancelReason = o.CancelReason,
                Channel = o.Channel,
            }).FirstOrDefaultAsync(ct);

        if (order is null)
        {
            return null;
        }

        var rows = await (
            from r in _db.OrderRows.AsNoTracking()
            where r.AccountId == accountId && r.HeaderId == headerId
            orderby r.RowId
            select new OrderRowResponse
            {
                RowId = r.RowId,
                ItemId = r.ItemId,
                VariantId = r.VariantId,
                ItemName = r.ItemName,
                ItemNameBn = r.ItemNameBn,
                VariantName = r.VariantName,
                VariantNameBn = r.VariantNameBn,
                ImageUrl = r.ImageUrl,
                Quantity = r.Quantity,
                Rate = r.Rate,
                Mrp = r.Mrp,
                LineAmount = r.LineAmount,
                DiscountAmount = r.DiscountAmount,
                TaxAmount = r.TaxAmount,
                LineTotal = r.LineTotal,
            }).ToListAsync(ct);

        return order with
        {
            StatusName = OrderStatus.ToName(order.Status),
            PaymentMethodName = PaymentMethod.ToName(order.PaymentMethod),
            PaymentStatusName = PaymentStatus.ToName(order.PaymentStatus),
            Rows = rows,
            Requests = await RequestsAsync(accountId, headerId, ct),
            History = await HistoryAsync(accountId, headerId, ct),
            Delivery = await _deliveries.GetForOrderAsync(accountId, headerId, ct),
            Payment = await _payments.GetResponseForOrderAsync(accountId, headerId, ct),
        };
    }

    private async Task<IReadOnlyList<OrderRequestResponse>> RequestsAsync(int accountId, int headerId, CancellationToken ct)
    {
        var rows = await (
            from q in _db.OrderRequests.AsNoTracking()
            where q.AccountId == accountId && q.HeaderId == headerId
            orderby q.RequestId
            select new OrderRequestResponse
            {
                RequestId = q.RequestId,
                Name = q.Name,
                Quantity = q.Quantity,
                Status = q.Status,
                ItemId = q.ItemId,
                AddedQuantity = q.AddedQuantity,
                Rate = q.Rate,
            }).ToListAsync(ct);

        return rows.Select(q => q with { StatusName = OrderRequestStatus.ToName(q.Status) }).ToList();
    }

    public async Task InsertRequestsAsync(int accountId, int branchId, int headerId, IReadOnlyList<RequestedItem> requests, int actingUserId, CancellationToken ct)
    {
        _db.OrderRequests.AddRange(requests.Select(q => new OrderRequest
        {
            HeaderId = headerId,
            AccountId = accountId,
            BranchId = branchId,
            Name = q.Name.Trim(),
            Quantity = q.Quantity,
            Status = OrderRequestStatus.Asked,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public Task<OrderRequestState?> GetRequestAsync(int accountId, int headerId, int requestId, CancellationToken ct) =>
        (from q in _db.OrderRequests.AsNoTracking()
         where q.AccountId == accountId && q.HeaderId == headerId && q.RequestId == requestId
         select new OrderRequestState(q.RequestId, q.HeaderId, q.Name, q.Quantity, q.Status)).FirstOrDefaultAsync(ct);

    public async Task<bool> ResolveRequestAsync(int accountId, int requestId, byte status, int? itemId, decimal? addedQuantity, decimal? rate, int actingUserId, CancellationToken ct) =>
        await (from q in _db.OrderRequests where q.AccountId == accountId && q.RequestId == requestId && q.Status == OrderRequestStatus.Asked select q)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.Status, status)
                .SetProperty(q => q.ItemId, itemId)
                .SetProperty(q => q.AddedQuantity, addedQuantity)
                .SetProperty(q => q.Rate, rate)
                .SetProperty(q => q.ResolvedAt, DateTime.UtcNow)
                .SetProperty(q => q.ResolvedBy, (int?)actingUserId), ct) == 1;

    public Task SetNotesAsync(int accountId, int headerId, string? notes, int actingUserId, CancellationToken ct) =>
        Orders(accountId, headerId).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.Notes, notes)
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct);

    public async Task<bool> ReopenAsync(int accountId, int headerId, int actingUserId, CancellationToken ct) =>
        await (from o in Orders(accountId, headerId) where o.Status == OrderStatus.Cancelled select o).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.Status, OrderStatus.Pending)
            .SetProperty(o => o.CancelledAt, (DateTime?)null)
            .SetProperty(o => o.CancelReason, (string?)null)
            .SetProperty(o => o.ReturnInventoryHeaderId, (int?)null)
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct) == 1;

    public async Task<bool> ClaimIfStatusAsync(int accountId, int headerId, byte status, int actingUserId, CancellationToken ct) =>
        await (from o in Orders(accountId, headerId) where o.Status == status select o).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedBy, (int?)actingUserId), ct) == 1;

    public async Task<int> CancelledByAsync(int accountId, int headerId, CancellationToken ct) =>
        await (from h in _db.OrderStatusHistories.AsNoTracking()
               where h.AccountId == accountId && h.HeaderId == headerId && h.ToStatus == OrderStatus.Cancelled
               orderby h.HistoryId descending
               select h.CreatedBy).FirstOrDefaultAsync(ct);

    public async Task<PagedResult<OrderListResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, OrderFilter filter, PageQuery query, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var rows =
            from o in _db.OrderHeaders.AsNoTracking()
            join c in _db.Customers.AsNoTracking() on new { o.AccountId, o.CustomerId } equals new { c.AccountId, c.CustomerId }
            where o.AccountId == accountId && !o.IsDeleted
            where allowed == null || allowed.Contains(o.BranchId)
            where filter.Status == null || o.Status == filter.Status
            where filter.Due != true || ((o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Completed) && (o.PaymentStatus == PaymentStatus.Pending || o.PaymentStatus == PaymentStatus.PartiallyPaid))
            where filter.CustomerId == null || o.CustomerId == filter.CustomerId
            where filter.From == null || o.OrderDate >= filter.From
            where filter.To == null || o.OrderDate < filter.To
            where term == null || o.OrderNo.Contains(term) || c.Name.Contains(term) || c.Phone!.Contains(term)
            orderby o.OrderDate descending, o.HeaderId descending
            select new OrderListResponse
            {
                HeaderId = o.HeaderId,
                OrderNo = o.OrderNo,
                OrderDate = o.OrderDate,
                Status = o.Status,
                BranchId = o.BranchId,
                CustomerId = o.CustomerId,
                CustomerName = c.Name,
                TotalAmount = o.TotalAmount,
                PaymentMethod = o.PaymentMethod,
                PaymentStatus = o.PaymentStatus,
                PaidAmount = _db.Payments.Where(p => p.AccountId == o.AccountId && p.OrderHeaderId == o.HeaderId).Select(p => p.PaidAmount).FirstOrDefault(),
                ItemCount = _db.OrderRows.Count(r => r.AccountId == o.AccountId && r.HeaderId == o.HeaderId),
                FirstImageUrl = _db.OrderRows.Where(r => r.AccountId == o.AccountId && r.HeaderId == o.HeaderId).OrderBy(r => r.RowId).Select(r => r.ImageUrl).FirstOrDefault(),
            };

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);
        var named = items.Select(o => o with { StatusName = OrderStatus.ToName(o.Status) }).ToList();

        return PagedResult<OrderListResponse>.Create(named, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<IReadOnlyList<OrderStatusHistoryResponse>> HistoryAsync(int accountId, int headerId, CancellationToken ct)
    {
        var rows = await (
            from h in _db.OrderStatusHistories.AsNoTracking()
            where h.AccountId == accountId && h.HeaderId == headerId
            orderby h.CreatedAt, h.HistoryId
            select new OrderStatusHistoryResponse { FromStatus = h.FromStatus, ToStatus = h.ToStatus, Remarks = h.Remarks, At = h.CreatedAt }).ToListAsync(ct);

        return rows.Select(h => h with { ToStatusName = OrderStatus.ToName(h.ToStatus) }).ToList();
    }

    private IQueryable<OrderHeader> Orders(int accountId, int headerId) =>
        from o in _db.OrderHeaders where o.AccountId == accountId && o.HeaderId == headerId select o;
}
