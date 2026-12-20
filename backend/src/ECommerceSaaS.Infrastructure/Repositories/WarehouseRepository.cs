using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class WarehouseRepository : IWarehouseRepository
{
    private readonly AppDbContext _db;

    public WarehouseRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<WarehouseResponse>> SearchAsync(
        int accountId,
        IReadOnlySet<int>? allowedBranchIds,
        int? branchId,
        PageQuery query,
        CancellationToken ct)
    {
        var branchIds = allowedBranchIds?.ToArray();
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search;

        var rows =
            from w in _db.Warehouses.AsNoTracking()
            where w.AccountId == accountId && !w.IsDeleted
            where branchIds == null || branchIds.Contains(w.BranchId)
            where branchId == null || w.BranchId == branchId
            where term == null || w.Name.Contains(term) || w.NameBn!.Contains(term) || w.WarehouseCode.Contains(term)
            select w;

        var total = await rows.CountAsync(ct);

        var ordered = (query.SortBy, query.IsDescending) switch
        {
            ("warehouseCode", false) => from w in rows orderby w.WarehouseCode select w,
            ("warehouseCode", true) => from w in rows orderby w.WarehouseCode descending select w,
            ("city", false) => from w in rows orderby w.City select w,
            ("city", true) => from w in rows orderby w.City descending select w,
            (_, true) => from w in rows orderby w.Name descending select w,
            _ => from w in rows orderby w.Name select w,
        };

        var page =
            from w in ordered.Skip(query.Skip).Take(query.SafePageSize)
            join b in _db.Branches.AsNoTracking() on w.BranchId equals b.BranchId
            where b.AccountId == accountId
            select new WarehouseResponse
            {
                WarehouseId = w.WarehouseId,
                BranchId = w.BranchId,
                BranchName = b.Name,
                BranchNameBn = b.NameBn,
                WarehouseCode = w.WarehouseCode,
                Name = w.Name,
                NameBn = w.NameBn,
                AddressLine1 = w.AddressLine1,
                AddressLine2 = w.AddressLine2,
                City = w.City,
                State = w.State,
                PostalCode = w.PostalCode,
                CountryCode = w.CountryCode,
                IsDefault = w.IsDefault,
                IsActive = w.IsActive,
            };

        var items = await page.ToListAsync(ct);

        return PagedResult<WarehouseResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<WarehouseResponse?> GetAsync(int accountId, int warehouseId, CancellationToken ct)
    {
        var query =
            from w in _db.Warehouses.AsNoTracking()
            join b in _db.Branches.AsNoTracking() on w.BranchId equals b.BranchId
            where w.AccountId == accountId && w.WarehouseId == warehouseId && !w.IsDeleted
            where b.AccountId == accountId
            select new WarehouseResponse
            {
                WarehouseId = w.WarehouseId,
                BranchId = w.BranchId,
                BranchName = b.Name,
                BranchNameBn = b.NameBn,
                WarehouseCode = w.WarehouseCode,
                Name = w.Name,
                NameBn = w.NameBn,
                AddressLine1 = w.AddressLine1,
                AddressLine2 = w.AddressLine2,
                City = w.City,
                State = w.State,
                PostalCode = w.PostalCode,
                CountryCode = w.CountryCode,
                IsDefault = w.IsDefault,
                IsActive = w.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> ExistsInBranchAsync(int accountId, int branchId, int warehouseId, CancellationToken ct)
    {
        var query =
            from w in _db.Warehouses.AsNoTracking()
            where w.WarehouseId == warehouseId
                  && w.AccountId == accountId
                  && w.BranchId == branchId
                  && !w.IsDeleted
                  && w.IsActive
            select w.WarehouseId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> CodeExistsAsync(
        int accountId,
        string warehouseCode,
        int? excludeWarehouseId,
        CancellationToken ct)
    {
        var query =
            from w in _db.Warehouses.AsNoTracking()
            where w.AccountId == accountId && w.WarehouseCode == warehouseCode && !w.IsDeleted
            where excludeWarehouseId == null || w.WarehouseId != excludeWarehouseId
            select w.WarehouseId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CountByBranchAsync(int accountId, int branchId, CancellationToken ct)
    {
        var query =
            from w in _db.Warehouses.AsNoTracking()
            where w.AccountId == accountId && w.BranchId == branchId && !w.IsDeleted
            select w.WarehouseId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, WarehouseWrite write, int actingUserId, CancellationToken ct)
    {
        var warehouse = new Warehouse
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            WarehouseCode = write.WarehouseCode,
            Name = write.Name,
            NameBn = write.NameBn,
            AddressLine1 = write.AddressLine1,
            AddressLine2 = write.AddressLine2,
            City = write.City,
            State = write.State,
            PostalCode = write.PostalCode,
            CountryCode = write.CountryCode,
            IsDefault = write.IsDefault,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync(ct);

        return warehouse.WarehouseId;
    }

    public async Task<bool> UpdateAsync(
        int accountId,
        int warehouseId,
        WarehouseWrite write,
        int actingUserId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from w in _db.Warehouses
            where w.AccountId == accountId && w.WarehouseId == warehouseId && !w.IsDeleted
            select w;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(w => w.WarehouseCode, write.WarehouseCode)
                .SetProperty(w => w.Name, write.Name)
                .SetProperty(w => w.NameBn, write.NameBn)
                .SetProperty(w => w.AddressLine1, write.AddressLine1)
                .SetProperty(w => w.AddressLine2, write.AddressLine2)
                .SetProperty(w => w.City, write.City)
                .SetProperty(w => w.State, write.State)
                .SetProperty(w => w.PostalCode, write.PostalCode)
                .SetProperty(w => w.CountryCode, write.CountryCode)
                .SetProperty(w => w.IsDefault, write.IsDefault)
                .SetProperty(w => w.IsActive, write.IsActive)
                .SetProperty(w => w.UpdatedAt, now)
                .SetProperty(w => w.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int warehouseId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from w in _db.Warehouses
            where w.AccountId == accountId && w.WarehouseId == warehouseId && !w.IsDeleted
            select w;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(w => w.IsDeleted, true)
                .SetProperty(w => w.IsActive, false)
                .SetProperty(w => w.IsDefault, false)
                .SetProperty(w => w.UpdatedAt, now)
                .SetProperty(w => w.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task ClearDefaultAsync(
        int accountId,
        int branchId,
        int keepWarehouseId,
        int actingUserId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from w in _db.Warehouses
            where w.AccountId == accountId
                  && w.BranchId == branchId
                  && w.WarehouseId != keepWarehouseId
                  && w.IsDefault
                  && !w.IsDeleted
            select w;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(w => w.IsDefault, false)
                .SetProperty(w => w.UpdatedAt, now)
                .SetProperty(w => w.UpdatedBy, (int?)actingUserId),
            ct);
    }
}
