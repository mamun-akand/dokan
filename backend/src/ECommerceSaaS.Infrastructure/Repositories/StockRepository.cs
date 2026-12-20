using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class StockRepository : IStockRepository
{
    private readonly AppDbContext _db;

    public StockRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<StockLevel>> GetLevelsAsync(int accountId, IReadOnlyList<StockKey> keys, CancellationToken ct)
    {
        if (keys.Count == 0)
        {
            return [];
        }

        var warehouseIds = keys.Select(k => k.WarehouseId).Distinct().ToArray();
        var itemIds = keys.Select(k => k.ItemId).Distinct().ToArray();

        var query =
            from s in _db.ItemBranchWarehouseStocks.AsNoTracking()
            where s.AccountId == accountId && warehouseIds.Contains(s.WarehouseId) && itemIds.Contains(s.ItemId)
            select new StockLevel(s.WarehouseId, s.ItemId, s.VariantId, s.Quantity, s.ReservedQuantity);

        var rows = await query.ToListAsync(ct);
        var wanted = keys.ToHashSet();

        return rows.Where(r => wanted.Contains(new StockKey(r.WarehouseId, r.ItemId, r.VariantId))).ToList();
    }

    public async Task<decimal?> ApplyDeltaAsync(int accountId, int branchId, int warehouseId, int itemId, int variantId, decimal delta, decimal? rate, int actingUserId, CancellationToken ct)
    {
        var balance = await UpdateAsync(accountId, warehouseId, itemId, variantId, delta, rate, actingUserId, ct);

        if (balance is not null || delta < 0)
        {
            return balance;
        }

        try
        {
            _db.ItemBranchWarehouseStocks.Add(new ItemBranchWarehouseStock
            {
                AccountId = accountId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ItemId = itemId,
                VariantId = variantId,
                Quantity = delta,
                ReservedQuantity = 0,
                AverageCost = rate ?? 0m,
                LastMovementAt = DateTime.UtcNow,
                CreatedBy = actingUserId,
            });

            await _db.SaveChangesAsync(ct);
            _db.ChangeTracker.Clear();

            return delta;
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();

            return await UpdateAsync(accountId, warehouseId, itemId, variantId, delta, rate, actingUserId, ct);
        }
    }

    private async Task<decimal?> UpdateAsync(int accountId, int warehouseId, int itemId, int variantId, decimal delta, decimal? rate, int actingUserId, CancellationToken ct)
    {
        var connection = _db.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();

        command.CommandText = """
            UPDATE dbo.ItemBranchWarehouseStock
            SET    AverageCost = CASE WHEN @Delta > 0 AND @Rate IS NOT NULL AND Quantity + @Delta > 0
                                      THEN ((Quantity * AverageCost) + (@Delta * @Rate)) / (Quantity + @Delta)
                                      ELSE AverageCost END,
                   Quantity       = Quantity + @Delta,
                   LastMovementAt = SYSUTCDATETIME(),
                   UpdatedAt      = SYSUTCDATETIME(),
                   UpdatedBy      = @UserId
            OUTPUT inserted.Quantity
            WHERE  AccountId   = @AccountId
              AND  WarehouseId = @WarehouseId
              AND  ItemId      = @ItemId
              AND  VariantId   = @VariantId
              AND  (Quantity - ReservedQuantity) + @Delta >= 0;
            """;
        command.Parameters.Add(new SqlParameter("@Delta", System.Data.SqlDbType.Decimal) { Precision = 18, Scale = 4, Value = delta });
        command.Parameters.Add(new SqlParameter("@Rate", System.Data.SqlDbType.Decimal) { Precision = 18, Scale = 4, Value = (object?)rate ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@UserId", actingUserId));
        command.Parameters.Add(new SqlParameter("@AccountId", accountId));
        command.Parameters.Add(new SqlParameter("@WarehouseId", warehouseId));
        command.Parameters.Add(new SqlParameter("@ItemId", itemId));
        command.Parameters.Add(new SqlParameter("@VariantId", variantId));

        var result = await command.ExecuteScalarAsync(ct);

        return result is null or DBNull ? null : (decimal)result;
    }

    public async Task<PagedResult<StockResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, int? warehouseId, int? itemId, bool lowOnly, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var allowed = branchIds?.ToArray();

        var rows =
            from s in _db.ItemBranchWarehouseStocks.AsNoTracking()
            join i in _db.Items.AsNoTracking() on new { s.AccountId, s.ItemId } equals new { i.AccountId, i.ItemId }
            join w in _db.Warehouses.AsNoTracking() on new { s.AccountId, s.WarehouseId } equals new { w.AccountId, w.WarehouseId }
            from u in _db.Units.AsNoTracking().Where(u => u.UnitId == i.UnitId && (u.AccountId == i.AccountId || u.AccountId == Accounts.Shared)).DefaultIfEmpty()
            join v0 in _db.ItemVariants.AsNoTracking() on new { s.AccountId, s.VariantId } equals new { v0.AccountId, v0.VariantId } into variants
            from v in variants.DefaultIfEmpty()
            where s.AccountId == accountId && !i.IsDeleted && !w.IsDeleted
            where allowed == null || allowed.Contains(s.BranchId)
            where warehouseId == null || s.WarehouseId == warehouseId
            where itemId == null || s.ItemId == itemId
            where !lowOnly || (s.Quantity - s.ReservedQuantity) <= i.ReorderLevel
            where term == null || i.Name.Contains(term) || i.NameBn!.Contains(term) || i.Code.Contains(term)
            select new StockResponse
            {
                BranchId = s.BranchId,
                WarehouseId = s.WarehouseId,
                WarehouseName = w.Name,
                WarehouseNameBn = w.NameBn,
                ItemId = s.ItemId,
                ItemCode = i.Code,
                ItemName = i.Name,
                ItemNameBn = i.NameBn,
                VariantId = s.VariantId,
                VariantName = v == null ? null : v.VariantName,
                VariantNameBn = v == null ? null : v.VariantNameBn,
                UnitShortName = u == null ? null : u.ShortName,
                UnitShortNameBn = u == null ? null : u.ShortNameBn,
                Quantity = s.Quantity,
                ReservedQuantity = s.ReservedQuantity,
                AvailableQuantity = s.Quantity - s.ReservedQuantity,
                ReorderLevel = i.ReorderLevel,
                AverageCost = s.AverageCost,
                LastMovementAt = s.LastMovementAt,
            };

        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(r => r.ItemName).ThenBy(r => r.VariantId).ThenBy(r => r.WarehouseId).Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return PagedResult<StockResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<IReadOnlyList<StockResponse>> ForItemAsync(int accountId, IReadOnlySet<int>? branchIds, int itemId, CancellationToken ct)
    {
        var page = await SearchAsync(accountId, branchIds, null, itemId, false, new PageQuery { PageSize = PagedResult<object>.MaxPageSize }, ct);

        return page.Items;
    }

    public async Task<PagedResult<StockMovementResponse>> HistoryAsync(int accountId, IReadOnlySet<int>? branchIds, int itemId, int? warehouseId, PageQuery query, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();

        var rows =
            from r in _db.InventoryRows.AsNoTracking()
            join h in _db.InventoryHeaders.AsNoTracking() on new { r.AccountId, r.HeaderId } equals new { h.AccountId, h.HeaderId }
            join w in _db.Warehouses.AsNoTracking() on new { r.AccountId, r.WarehouseId } equals new { w.AccountId, w.WarehouseId }
            where r.AccountId == accountId && r.ItemId == itemId && h.Status == DocumentStatus.Posted && !h.IsDeleted
            where allowed == null || allowed.Contains(r.BranchId)
            where warehouseId == null || r.WarehouseId == warehouseId
            orderby r.CreatedAt descending, r.RowId descending
            select new StockMovementResponse
            {
                RowId = r.RowId,
                HeaderId = r.HeaderId,
                TransactionType = h.TransactionType,
                TransactionTypeName = string.Empty,
                At = r.CreatedAt,
                WarehouseId = r.WarehouseId,
                WarehouseName = w.Name,
                WarehouseNameBn = w.NameBn,
                VariantId = r.VariantId,
                Quantity = r.Quantity,
                Direction = r.Direction,
                BalanceAfter = r.BalanceAfter,
                ReferenceNo = h.ReferenceNo,
                Remarks = r.Remarks ?? h.Remarks,
            };

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);
        var named = items.Select(m => m with { TransactionTypeName = InventoryTransactionType.ToName(m.TransactionType) }).ToList();

        return PagedResult<StockMovementResponse>.Create(named, total, query.SafePageNumber, query.SafePageSize);
    }
}
