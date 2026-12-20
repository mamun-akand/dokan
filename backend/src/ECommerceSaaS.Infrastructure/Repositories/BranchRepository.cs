using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class BranchRepository : IBranchRepository
{
    private readonly AppDbContext _db;

    public BranchRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<BranchResponse>> SearchAsync(
        int accountId,
        IReadOnlySet<int>? allowedBranchIds,
        PageQuery query,
        CancellationToken ct)
    {
        var branchIds = allowedBranchIds?.ToArray();
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search;

        var rows =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && !b.IsDeleted
            where branchIds == null || branchIds.Contains(b.BranchId)
            where term == null || b.Name.Contains(term) || b.NameBn!.Contains(term) || b.BranchCode.Contains(term)
            select b;

        var total = await rows.CountAsync(ct);

        var ordered = (query.SortBy, query.IsDescending) switch
        {
            ("branchCode", false) => from b in rows orderby b.BranchCode select b,
            ("branchCode", true) => from b in rows orderby b.BranchCode descending select b,
            ("city", false) => from b in rows orderby b.City select b,
            ("city", true) => from b in rows orderby b.City descending select b,
            (_, true) => from b in rows orderby b.Name descending select b,
            _ => from b in rows orderby b.Name select b,
        };

        var page =
            from b in ordered.Skip(query.Skip).Take(query.SafePageSize)
            select new BranchResponse
            {
                BranchId = b.BranchId,
                BranchCode = b.BranchCode,
                Name = b.Name,
                NameBn = b.NameBn,
                Phone = b.Phone,
                Email = b.Email,
                AddressLine1 = b.AddressLine1,
                AddressLine2 = b.AddressLine2,
                City = b.City,
                State = b.State,
                PostalCode = b.PostalCode,
                CountryCode = b.CountryCode,
                IsDefault = b.IsDefault,
                IsActive = b.IsActive,
                Latitude = b.Latitude,
                Longitude = b.Longitude,
            };

        var items = await page.ToListAsync(ct);

        return PagedResult<BranchResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<BranchResponse?> GetAsync(int accountId, int branchId, CancellationToken ct)
    {
        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted
            select new BranchResponse
            {
                BranchId = b.BranchId,
                BranchCode = b.BranchCode,
                Name = b.Name,
                NameBn = b.NameBn,
                Phone = b.Phone,
                Email = b.Email,
                AddressLine1 = b.AddressLine1,
                AddressLine2 = b.AddressLine2,
                City = b.City,
                State = b.State,
                PostalCode = b.PostalCode,
                CountryCode = b.CountryCode,
                IsDefault = b.IsDefault,
                IsActive = b.IsActive,
                Latitude = b.Latitude,
                Longitude = b.Longitude,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<AuthBranchResponse>> ListForUserAsync(
        int accountId,
        IReadOnlySet<int>? allowedBranchIds,
        int? defaultBranchId,
        CancellationToken ct)
    {
        var branchIds = allowedBranchIds?.ToArray();

        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && !b.IsDeleted && b.IsActive
            where branchIds == null || branchIds.Contains(b.BranchId)
            orderby b.Name
            select new AuthBranchResponse(
                b.BranchId,
                b.Name,
                b.NameBn,
                defaultBranchId == null ? b.IsDefault : b.BranchId == defaultBranchId,
                b.AddressLine1,
                b.City,
                b.Phone,
                b.Latitude,
                b.Longitude);

        return await query.ToListAsync(ct);
    }

    public async Task<bool> ExistsAsync(int accountId, int branchId, CancellationToken ct)
    {
        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted && b.IsActive
            select b.BranchId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> CodeExistsAsync(
        int accountId,
        string branchCode,
        int? excludeBranchId,
        CancellationToken ct)
    {
        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && b.BranchCode == branchCode && !b.IsDeleted
            where excludeBranchId == null || b.BranchId != excludeBranchId
            select b.BranchId;

        return await query.AnyAsync(ct);
    }

    public async Task<int?> GetDefaultBranchIdAsync(int accountId, CancellationToken ct)
    {
        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && !b.IsDeleted && b.IsActive
            orderby b.IsDefault descending, b.BranchId
            select (int?)b.BranchId;

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<int> CountActiveAsync(int accountId, CancellationToken ct)
    {
        var query =
            from b in _db.Branches.AsNoTracking()
            where b.AccountId == accountId && !b.IsDeleted
            select b.BranchId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, BranchWrite write, int actingUserId, CancellationToken ct)
    {
        var branch = new Branch
        {
            AccountId = accountId,
            BranchCode = write.BranchCode,
            Name = write.Name,
            NameBn = write.NameBn,
            Phone = write.Phone,
            Email = write.Email,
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

        _db.Branches.Add(branch);
        await _db.SaveChangesAsync(ct);

        return branch.BranchId;
    }

    public async Task<bool> SetLocationAsync(
        int accountId,
        int branchId,
        decimal? latitude,
        decimal? longitude,
        int actingUserId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Branches
            where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted
            select b;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.Latitude, latitude)
                .SetProperty(b => b.Longitude, longitude)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> UpdateAsync(
        int accountId,
        int branchId,
        BranchWrite write,
        int actingUserId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Branches
            where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted
            select b;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.BranchCode, write.BranchCode)
                .SetProperty(b => b.Name, write.Name)
                .SetProperty(b => b.NameBn, write.NameBn)
                .SetProperty(b => b.Phone, write.Phone)
                .SetProperty(b => b.Email, write.Email)
                .SetProperty(b => b.AddressLine1, write.AddressLine1)
                .SetProperty(b => b.AddressLine2, write.AddressLine2)
                .SetProperty(b => b.City, write.City)
                .SetProperty(b => b.State, write.State)
                .SetProperty(b => b.PostalCode, write.PostalCode)
                .SetProperty(b => b.CountryCode, write.CountryCode)
                .SetProperty(b => b.IsDefault, write.IsDefault)
                .SetProperty(b => b.IsActive, write.IsActive)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int branchId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Branches
            where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted
            select b;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.IsDeleted, true)
                .SetProperty(b => b.IsActive, false)
                .SetProperty(b => b.IsDefault, false)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task ClearDefaultAsync(int accountId, int keepBranchId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Branches
            where b.AccountId == accountId && b.BranchId != keepBranchId && b.IsDefault && !b.IsDeleted
            select b;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.IsDefault, false)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);
    }
}
