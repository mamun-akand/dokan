using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly AppDbContext _db;

    public ReportRepository(AppDbContext db) => _db = db;

    public async Task<SalesSummaryResponse> SalesSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var orders = Orders(accountId, branchIds, branchId, fromUtc, toUtc);

        var sold =
            from o in orders
            where o.Status != OrderStatus.Cancelled
            group o by 1 into g
            select new { Orders = g.Count(), Revenue = g.Sum(o => o.TotalAmount), Discount = g.Sum(o => o.DiscountAmount), Tax = g.Sum(o => o.TaxAmount), Delivery = g.Sum(o => o.DeliveryCharge) };

        var totals = await sold.FirstOrDefaultAsync(ct);
        var cancelled = await orders.CountAsync(o => o.Status == OrderStatus.Cancelled, ct);

        var byDay = await (
            from o in orders
            where o.Status != OrderStatus.Cancelled
            group o by o.OrderDate.Date into g
            orderby g.Key
            select new SalesByDayRow(g.Key, g.Count(), g.Sum(o => o.TotalAmount))).ToListAsync(ct);

        return new SalesSummaryResponse
        {
            From = fromUtc,
            To = toUtc,
            Orders = totals?.Orders ?? 0,
            CancelledOrders = cancelled,
            Revenue = totals?.Revenue ?? 0m,
            Discount = totals?.Discount ?? 0m,
            Tax = totals?.Tax ?? 0m,
            DeliveryCharges = totals?.Delivery ?? 0m,
            AverageOrder = totals is { Orders: > 0 } ? Math.Round(totals.Revenue / totals.Orders, 2) : 0m,
            ByDay = byDay,
        };
    }

    public async Task<IReadOnlyList<SalesByBranchRow>> SalesByBranchAsync(int accountId, IReadOnlySet<int>? branchIds, DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        await (from o in Orders(accountId, branchIds, null, fromUtc, toUtc)
               join b in _db.Branches.AsNoTracking() on new { o.AccountId, o.BranchId } equals new { b.AccountId, b.BranchId }
               where o.Status != OrderStatus.Cancelled
               group o by new { o.BranchId, b.Name, b.NameBn } into g
               orderby g.Sum(o => o.TotalAmount) descending
               select new SalesByBranchRow(g.Key.BranchId, g.Key.Name, g.Key.NameBn, g.Count(), g.Sum(o => o.TotalAmount))).ToListAsync(ct);

    public async Task<IReadOnlyList<TopItemRow>> TopItemsAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime fromUtc, DateTime toUtc, int take, CancellationToken ct) =>
        await (from r in _db.OrderRows.AsNoTracking()
               join o in Orders(accountId, branchIds, branchId, fromUtc, toUtc) on new { r.AccountId, r.HeaderId } equals new { o.AccountId, o.HeaderId }
               where o.Status != OrderStatus.Cancelled
               group r by new { r.ItemId, r.ItemName, r.ItemNameBn, r.ImageUrl } into g
               orderby g.Sum(r => r.LineTotal) descending
               select new TopItemRow(g.Key.ItemId, g.Key.ItemName, g.Key.ItemNameBn, g.Key.ImageUrl, g.Sum(r => r.Quantity), g.Sum(r => r.LineTotal), g.Select(r => r.HeaderId).Distinct().Count()))
            .Take(take).ToListAsync(ct);

    public async Task<PurchaseSummaryResponse> PurchaseSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();

        var purchases =
            from p in _db.PurchaseHeaders.AsNoTracking()
            where p.AccountId == accountId && !p.IsDeleted && p.Status == DocumentStatus.Posted
            where allowed == null || allowed.Contains(p.BranchId)
            where branchId == null || p.BranchId == branchId
            where p.PurchaseDate >= fromUtc && p.PurchaseDate < toUtc
            select p;

        var totals = await (from p in purchases group p by 1 into g select new { Count = g.Count(), Amount = g.Sum(p => p.TotalAmount), Paid = g.Sum(p => p.PaidAmount) }).FirstOrDefaultAsync(ct);

        var bySupplier = await (
            from p in purchases
            join s in _db.Suppliers.AsNoTracking() on new { p.AccountId, p.SupplierId } equals new { s.AccountId, s.SupplierId }
            group p by new { p.SupplierId, s.Name, s.NameBn } into g
            orderby g.Sum(p => p.TotalAmount) descending
            select new SupplierSpendRow(g.Key.SupplierId, g.Key.Name, g.Key.NameBn, g.Count(), g.Sum(p => p.TotalAmount))).ToListAsync(ct);

        return new PurchaseSummaryResponse(fromUtc, toUtc, totals?.Count ?? 0, totals?.Amount ?? 0m, totals?.Paid ?? 0m, bySupplier);
    }

    public async Task<OrderSummaryResponse> OrderSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime todayFromUtc, CancellationToken ct)
    {
        var all = Orders(accountId, branchIds, branchId, null, null);

        var byStatus = await (
            from o in all
            group o by o.Status into g
            orderby g.Key
            select new OrderStatusCountRow(g.Key, string.Empty, g.Count(), g.Sum(o => o.TotalAmount))).ToListAsync(ct);

        var today = from o in all where o.OrderDate >= todayFromUtc && o.Status != OrderStatus.Cancelled select o;

        var due = from o in all
                  where (o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Completed)
                  where o.PaymentStatus == PaymentStatus.Pending || o.PaymentStatus == PaymentStatus.PartiallyPaid
                  select new { o.TotalAmount, Paid = _db.Payments.Where(p => p.AccountId == o.AccountId && p.OrderHeaderId == o.HeaderId).Select(p => p.PaidAmount).FirstOrDefault() };

        return new OrderSummaryResponse(
            byStatus.Select(r => r with { StatusName = OrderStatus.ToName(r.Status) }).ToList(),
            await today.CountAsync(ct),
            await today.SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0m,
            await all.CountAsync(o => o.Status == OrderStatus.Pending, ct),
            await all.CountAsync(o => o.Status == OrderStatus.OutForDelivery, ct),
            await due.CountAsync(ct),
            await due.SumAsync(o => (decimal?)(o.TotalAmount - o.Paid), ct) ?? 0m);
    }

    public async Task<IReadOnlyList<CustomerSummaryRow>> CustomerSummaryAsync(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime fromUtc, DateTime toUtc, int take, CancellationToken ct) =>
        await (from o in Orders(accountId, branchIds, branchId, fromUtc, toUtc)
               join c in _db.Customers.AsNoTracking() on new { o.AccountId, o.CustomerId } equals new { c.AccountId, c.CustomerId }
               where o.Status != OrderStatus.Cancelled
               group o by new { o.CustomerId, c.Name, c.Phone } into g
               orderby g.Sum(o => o.TotalAmount) descending
               select new CustomerSummaryRow(g.Key.CustomerId, g.Key.Name, g.Key.Phone, g.Count(), g.Sum(o => o.TotalAmount), g.Max(o => (DateTime?)o.OrderDate)))
            .Take(take).ToListAsync(ct);

    private IQueryable<OrderHeader> Orders(int accountId, IReadOnlySet<int>? branchIds, int? branchId, DateTime? fromUtc, DateTime? toUtc)
    {
        var allowed = branchIds?.ToArray();

        return from o in _db.OrderHeaders.AsNoTracking()
               where o.AccountId == accountId && !o.IsDeleted
               where allowed == null || allowed.Contains(o.BranchId)
               where branchId == null || o.BranchId == branchId
               where fromUtc == null || o.OrderDate >= fromUtc
               where toUtc == null || o.OrderDate < toUtc
               select o;
    }
}
