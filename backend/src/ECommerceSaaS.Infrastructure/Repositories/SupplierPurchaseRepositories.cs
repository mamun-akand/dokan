using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class SupplierRepository : ISupplierRepository
{
    private readonly AppDbContext _db;

    public SupplierRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<SupplierResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var rows =
            from s in Suppliers(accountId)
            where term == null || s.Name.Contains(term) || s.NameBn!.Contains(term) || s.Code.Contains(term) || s.Phone!.Contains(term)
            orderby s.Name
            select s;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return PagedResult<SupplierResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public Task<SupplierResponse?> GetAsync(int accountId, int supplierId, CancellationToken ct) =>
        Suppliers(accountId).FirstOrDefaultAsync(s => s.SupplierId == supplierId, ct);

    public Task<bool> CodeExistsAsync(int accountId, string code, int? exceptSupplierId, CancellationToken ct) =>
        (from s in _db.Suppliers.AsNoTracking()
         where s.AccountId == accountId && s.Code == code && !s.IsDeleted && (exceptSupplierId == null || s.SupplierId != exceptSupplierId)
         select s.SupplierId).AnyAsync(ct);

    public async Task<int> InsertAsync(int accountId, SupplierWrite write, int actingUserId, CancellationToken ct)
    {
        var supplier = new Supplier
        {
            AccountId = accountId,
            BranchId = 0,
            Code = write.Code,
            Name = write.Name,
            NameBn = write.NameBn,
            ContactName = write.ContactName,
            Phone = write.Phone,
            Email = write.Email,
            Address = write.Address,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync(ct);

        return supplier.SupplierId;
    }

    public async Task<bool> UpdateAsync(int accountId, int supplierId, SupplierWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from s in _db.Suppliers
            where s.AccountId == accountId && s.SupplierId == supplierId && !s.IsDeleted
            select s;

        return await rows.ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Code, write.Code)
            .SetProperty(x => x.Name, write.Name)
            .SetProperty(x => x.NameBn, write.NameBn)
            .SetProperty(x => x.ContactName, write.ContactName)
            .SetProperty(x => x.Phone, write.Phone)
            .SetProperty(x => x.Email, write.Email)
            .SetProperty(x => x.Address, write.Address)
            .SetProperty(x => x.IsActive, write.IsActive)
            .SetProperty(x => x.UpdatedAt, now)
            .SetProperty(x => x.UpdatedBy, (int?)actingUserId), ct) > 0;
    }

    private IQueryable<SupplierResponse> Suppliers(int accountId) =>
        from s in _db.Suppliers.AsNoTracking()
        where s.AccountId == accountId && !s.IsDeleted
        select new SupplierResponse
        {
            SupplierId = s.SupplierId,
            Code = s.Code,
            Name = s.Name,
            NameBn = s.NameBn,
            ContactName = s.ContactName,
            Phone = s.Phone,
            Email = s.Email,
            Address = s.Address,
            Balance = s.Balance,
            IsActive = s.IsActive,
        };
}

public sealed class PurchaseRepository : IPurchaseRepository
{
    private readonly AppDbContext _db;

    public PurchaseRepository(AppDbContext db) => _db = db;

    public async Task<int> InsertAsync(int accountId, PurchaseHeaderWrite header, IReadOnlyList<PurchaseRowWrite> rows, byte status, int actingUserId, CancellationToken ct)
    {
        var entity = new PurchaseHeader
        {
            AccountId = accountId,
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            SupplierId = header.SupplierId,
            PurchaseNo = header.PurchaseNo,
            PurchaseDate = header.PurchaseDate,
            SupplierInvoiceNo = header.SupplierInvoiceNo,
            SubTotal = header.SubTotal,
            DiscountAmount = header.DiscountAmount,
            TaxAmount = header.TaxAmount,
            TotalAmount = header.TotalAmount,
            PaymentStatus = 1,
            Status = status,
            Remarks = header.Remarks,
            CreatedBy = actingUserId,
        };

        _db.PurchaseHeaders.Add(entity);
        await _db.SaveChangesAsync(ct);

        _db.PurchaseRows.AddRange(rows.Select(r => new PurchaseRow
        {
            HeaderId = entity.HeaderId,
            AccountId = accountId,
            BranchId = header.BranchId,
            WarehouseId = header.WarehouseId,
            ItemId = r.ItemId,
            VariantId = r.VariantId,
            Quantity = r.Quantity,
            Rate = r.Rate,
            DiscountAmount = r.DiscountAmount,
            TaxPercentage = r.TaxPercentage,
            TaxAmount = r.TaxAmount,
            LineTotal = r.LineTotal,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return entity.HeaderId;
    }

    public Task<PurchaseState?> GetStateAsync(int accountId, int headerId, CancellationToken ct) =>
        (from h in _db.PurchaseHeaders.AsNoTracking()
         where h.AccountId == accountId && h.HeaderId == headerId && !h.IsDeleted
         select new PurchaseState(h.HeaderId, h.BranchId, h.WarehouseId, h.Status, h.InventoryHeaderId)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<PurchaseRowWrite>> GetRowsAsync(int accountId, int headerId, CancellationToken ct) =>
        await (from r in _db.PurchaseRows.AsNoTracking()
               where r.AccountId == accountId && r.HeaderId == headerId
               select new PurchaseRowWrite(r.ItemId, r.VariantId, r.Quantity, r.Rate, r.DiscountAmount, r.TaxPercentage, r.TaxAmount, r.LineTotal)).ToListAsync(ct);

    public async Task MarkPostedAsync(int accountId, int headerId, int inventoryHeaderId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        await (from h in _db.PurchaseHeaders where h.AccountId == accountId && h.HeaderId == headerId select h)
            .ExecuteUpdateAsync(s => s
                .SetProperty(h => h.Status, DocumentStatus.Posted)
                .SetProperty(h => h.InventoryHeaderId, inventoryHeaderId)
                .SetProperty(h => h.PostedAt, now)
                .SetProperty(h => h.PostedBy, actingUserId)
                .SetProperty(h => h.UpdatedAt, now)
                .SetProperty(h => h.UpdatedBy, (int?)actingUserId), ct);
    }

    public async Task<PurchaseResponse?> GetAsync(int accountId, int headerId, CancellationToken ct)
    {
        var header = await Headers(accountId).FirstOrDefaultAsync(h => h.HeaderId == headerId, ct);

        if (header is null)
        {
            return null;
        }

        var rows =
            from r in _db.PurchaseRows.AsNoTracking()
            join i in _db.Items.AsNoTracking() on new { r.AccountId, r.ItemId } equals new { i.AccountId, i.ItemId }
            join v0 in _db.ItemVariants.AsNoTracking() on new { r.AccountId, r.VariantId } equals new { v0.AccountId, v0.VariantId } into variants
            from v in variants.DefaultIfEmpty()
            where r.AccountId == accountId && r.HeaderId == headerId
            orderby r.RowId
            select new PurchaseRowResponse
            {
                RowId = r.RowId,
                ItemId = r.ItemId,
                ItemName = i.Name,
                ItemNameBn = i.NameBn,
                VariantId = r.VariantId,
                VariantName = v == null ? null : v.VariantName,
                Quantity = r.Quantity,
                Rate = r.Rate,
                DiscountAmount = r.DiscountAmount,
                TaxAmount = r.TaxAmount,
                LineTotal = r.LineTotal,
            };

        return header with { Rows = await rows.ToListAsync(ct) };
    }

    public async Task<PagedResult<PurchaseResponse>> SearchAsync(int accountId, IReadOnlySet<int>? branchIds, int? supplierId, DateTime? fromUtc, DateTime? toUtc, PageQuery query, CancellationToken ct)
    {
        var allowed = branchIds?.ToArray();

        var rows =
            from h in Headers(accountId)
            where allowed == null || allowed.Contains(h.BranchId)
            where supplierId == null || h.SupplierId == supplierId
            where fromUtc == null || h.PurchaseDate >= fromUtc
            where toUtc == null || h.PurchaseDate < toUtc
            orderby h.PurchaseDate descending, h.HeaderId descending
            select h;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return PagedResult<PurchaseResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    private IQueryable<PurchaseResponse> Headers(int accountId) =>
        from h in _db.PurchaseHeaders.AsNoTracking()
        join w in _db.Warehouses.AsNoTracking() on new { h.AccountId, h.WarehouseId } equals new { w.AccountId, w.WarehouseId }
        join s in _db.Suppliers.AsNoTracking() on new { h.AccountId, h.SupplierId } equals new { s.AccountId, s.SupplierId }
        where h.AccountId == accountId && !h.IsDeleted
        select new PurchaseResponse
        {
            HeaderId = h.HeaderId,
            PurchaseNo = h.PurchaseNo,
            PurchaseDate = h.PurchaseDate,
            BranchId = h.BranchId,
            WarehouseId = h.WarehouseId,
            WarehouseName = w.Name,
            SupplierId = h.SupplierId,
            SupplierName = s.Name,
            SupplierNameBn = s.NameBn,
            SupplierInvoiceNo = h.SupplierInvoiceNo,
            SubTotal = h.SubTotal,
            DiscountAmount = h.DiscountAmount,
            TaxAmount = h.TaxAmount,
            TotalAmount = h.TotalAmount,
            PaidAmount = h.PaidAmount,
            Status = h.Status,
            InventoryHeaderId = h.InventoryHeaderId,
            PostedAt = h.PostedAt,
            Remarks = h.Remarks,
        };
}
