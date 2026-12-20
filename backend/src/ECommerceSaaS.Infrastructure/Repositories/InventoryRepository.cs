using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _db;

    public InventoryRepository(AppDbContext db) => _db = db;

    public async Task<int> InsertHeaderAsync(int accountId, InventoryHeaderWrite write, byte status, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var header = new InventoryHeader
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            WarehouseId = write.WarehouseId,
            TransactionType = write.TransactionType,
            TransactionDate = write.TransactionDate ?? now,
            ReferenceNo = write.ReferenceNo,
            SourceDocumentType = write.SourceDocumentType,
            SourceHeaderId = write.SourceHeaderId,
            Reason = write.Reason,
            Remarks = write.Remarks,
            Status = status,
            PostedAt = status == DocumentStatus.Posted ? now : null,
            PostedBy = status == DocumentStatus.Posted ? actingUserId : null,
            CreatedBy = actingUserId,
        };

        _db.InventoryHeaders.Add(header);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return header.HeaderId;
    }

    public async Task InsertRowsAsync(int accountId, int headerId, int branchId, int warehouseId, IReadOnlyList<PostedInventoryLine> lines, IReadOnlyList<InventoryLine> source, short direction, int actingUserId, CancellationToken ct)
    {
        var rateByKey = source.ToDictionary(l => (l.ItemId, l.VariantId), l => l.Rate);

        _db.InventoryRows.AddRange(lines.Select(l => new InventoryRow
        {
            HeaderId = headerId,
            AccountId = accountId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ItemId = l.ItemId,
            VariantId = l.VariantId,
            Quantity = l.Quantity,
            Rate = rateByKey.GetValueOrDefault((l.ItemId, l.VariantId)),
            Amount = Math.Round(l.Quantity * rateByKey.GetValueOrDefault((l.ItemId, l.VariantId)), 2, MidpointRounding.AwayFromZero),
            Direction = direction,
            BalanceAfter = l.BalanceAfter,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task MarkPostedAsync(int accountId, int headerId, decimal totalQuantity, decimal totalAmount, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from h in _db.InventoryHeaders
            where h.AccountId == accountId && h.HeaderId == headerId
            select h;

        await rows.ExecuteUpdateAsync(s => s
            .SetProperty(h => h.Status, DocumentStatus.Posted)
            .SetProperty(h => h.TotalQuantity, totalQuantity)
            .SetProperty(h => h.TotalAmount, totalAmount)
            .SetProperty(h => h.PostedAt, now)
            .SetProperty(h => h.PostedBy, actingUserId)
            .SetProperty(h => h.UpdatedAt, now)
            .SetProperty(h => h.UpdatedBy, (int?)actingUserId), ct);
    }

    public async Task LinkCounterAsync(int accountId, int headerId, int counterHeaderId, CancellationToken ct)
    {
        var rows =
            from h in _db.InventoryHeaders
            where h.AccountId == accountId && h.HeaderId == headerId
            select h;

        await rows.ExecuteUpdateAsync(s => s.SetProperty(h => h.CounterHeaderId, counterHeaderId), ct);
    }

    public async Task<InventoryHeaderResponse?> GetAsync(int accountId, int headerId, CancellationToken ct)
    {
        var header = await Headers(accountId).FirstOrDefaultAsync(h => h.HeaderId == headerId, ct);

        if (header is null)
        {
            return null;
        }

        var rows =
            from r in _db.InventoryRows.AsNoTracking()
            join i in _db.Items.AsNoTracking() on new { r.AccountId, r.ItemId } equals new { i.AccountId, i.ItemId }
            join v0 in _db.ItemVariants.AsNoTracking() on new { r.AccountId, r.VariantId } equals new { v0.AccountId, v0.VariantId } into variants
            from v in variants.DefaultIfEmpty()
            where r.AccountId == accountId && r.HeaderId == headerId
            orderby r.RowId
            select new InventoryRowResponse
            {
                RowId = r.RowId,
                ItemId = r.ItemId,
                ItemName = i.Name,
                ItemNameBn = i.NameBn,
                ItemCode = i.Code,
                VariantId = r.VariantId,
                VariantName = v == null ? null : v.VariantName,
                VariantNameBn = v == null ? null : v.VariantNameBn,
                Quantity = r.Quantity,
                Rate = r.Rate,
                Amount = r.Amount,
                Direction = r.Direction,
                BalanceAfter = r.BalanceAfter,
            };

        return header with { Rows = await rows.ToListAsync(ct) };
    }

    public async Task<PagedResult<InventoryHeaderResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, InventoryFilter filter, PageQuery query, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();

        var rows =
            from h in Headers(accountId)
            where allowed == null || allowed.Contains(h.BranchId)
            where filter.TransactionType == null || h.TransactionType == filter.TransactionType
            where filter.WarehouseId == null || h.WarehouseId == filter.WarehouseId
            where filter.From == null || h.TransactionDate >= filter.From
            where filter.To == null || h.TransactionDate < filter.To
            orderby h.TransactionDate descending, h.HeaderId descending
            select h;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return PagedResult<InventoryHeaderResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<IReadOnlySet<int>> ItemsWithOpeningStockAsync(int accountId, int warehouseId, IReadOnlyList<int> itemIds, CancellationToken ct)
    {
        var ids = itemIds.ToArray();

        var query =
            from r in _db.InventoryRows.AsNoTracking()
            join h in _db.InventoryHeaders.AsNoTracking() on new { r.AccountId, r.HeaderId } equals new { h.AccountId, h.HeaderId }
            where r.AccountId == accountId && r.WarehouseId == warehouseId && ids.Contains(r.ItemId)
            where h.TransactionType == InventoryTransactionType.OpeningStock && h.Status == DocumentStatus.Posted && !h.IsDeleted
            select r.ItemId;

        return (await query.Distinct().ToListAsync(ct)).ToHashSet();
    }

    private IQueryable<InventoryHeaderResponse> Headers(int accountId) =>
        from h in _db.InventoryHeaders.AsNoTracking()
        join w in _db.Warehouses.AsNoTracking() on new { h.AccountId, h.WarehouseId } equals new { w.AccountId, w.WarehouseId }
        where h.AccountId == accountId && !h.IsDeleted
        select new InventoryHeaderResponse
        {
            HeaderId = h.HeaderId,
            BranchId = h.BranchId,
            WarehouseId = h.WarehouseId,
            WarehouseName = w.Name,
            WarehouseNameBn = w.NameBn,
            TransactionType = h.TransactionType,
            TransactionTypeName = h.TransactionType == InventoryTransactionType.OpeningStock ? "OpeningStock"
                : h.TransactionType == InventoryTransactionType.Purchase ? "Purchase"
                : h.TransactionType == InventoryTransactionType.PurchaseReturn ? "PurchaseReturn"
                : h.TransactionType == InventoryTransactionType.Sales ? "Sales"
                : h.TransactionType == InventoryTransactionType.SalesReturn ? "SalesReturn"
                : h.TransactionType == InventoryTransactionType.AdjustmentPositive ? "AdjustmentPositive"
                : h.TransactionType == InventoryTransactionType.AdjustmentNegative ? "AdjustmentNegative"
                : h.TransactionType == InventoryTransactionType.TransferOut ? "TransferOut"
                : h.TransactionType == InventoryTransactionType.TransferIn ? "TransferIn"
                : "DamageLoss",
            TransactionDate = h.TransactionDate,
            ReferenceNo = h.ReferenceNo,
            SourceDocumentType = h.SourceDocumentType,
            SourceHeaderId = h.SourceHeaderId,
            CounterHeaderId = h.CounterHeaderId,
            TotalQuantity = h.TotalQuantity,
            TotalAmount = h.TotalAmount,
            Reason = h.Reason,
            Remarks = h.Remarks,
            Status = h.Status,
            PostedAt = h.PostedAt,
        };
}
