using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly AppDbContext _db;

    public RoleRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<RoleResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search;

        var rows =
            from r in _db.Roles.AsNoTracking()
            where r.AccountId == accountId && !r.IsDeleted
            where term == null || r.Name.Contains(term) || r.NameBn!.Contains(term) || r.RoleCode.Contains(term)
            select r;

        var total = await rows.CountAsync(ct);

        var ordered = (query.SortBy, query.IsDescending) switch
        {
            ("roleCode", false) => from r in rows orderby r.RoleCode select r,
            ("roleCode", true) => from r in rows orderby r.RoleCode descending select r,
            (_, true) => from r in rows orderby r.Name descending select r,
            _ => from r in rows orderby r.Name select r,
        };

        var page =
            from r in ordered.Skip(query.Skip).Take(query.SafePageSize)
            select new RoleResponse
            {
                RoleId = r.RoleId,
                RoleCode = r.RoleCode,
                Name = r.Name,
                NameBn = r.NameBn,
                Description = r.Description,
                IsSystemRole = r.IsSystemRole,
                IsActive = r.IsActive,
            };

        var items = await page.ToListAsync(ct);

        return PagedResult<RoleResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<RoleResponse?> GetAsync(int accountId, int roleId, CancellationToken ct)
    {
        var query =
            from r in _db.Roles.AsNoTracking()
            where r.AccountId == accountId && r.RoleId == roleId && !r.IsDeleted
            select new RoleResponse
            {
                RoleId = r.RoleId,
                RoleCode = r.RoleCode,
                Name = r.Name,
                NameBn = r.NameBn,
                Description = r.Description,
                IsSystemRole = r.IsSystemRole,
                IsActive = r.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<RoleResponse?> GetByCodeAsync(int accountId, string roleCode, CancellationToken ct)
    {
        var query =
            from r in _db.Roles.AsNoTracking()
            where r.AccountId == accountId && r.RoleCode == roleCode && !r.IsDeleted && r.IsActive
            select new RoleResponse
            {
                RoleId = r.RoleId,
                RoleCode = r.RoleCode,
                Name = r.Name,
                NameBn = r.NameBn,
                Description = r.Description,
                IsSystemRole = r.IsSystemRole,
                IsActive = r.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetPermissionCodesAsync(int accountId, int roleId, CancellationToken ct)
    {
        var query =
            from rp in _db.RolePermissions.AsNoTracking()
            join p in _db.Permissions.AsNoTracking() on rp.PermissionId equals p.PermissionId
            where rp.AccountId == accountId && rp.RoleId == roleId && !rp.IsDeleted && rp.IsActive
            where !p.IsDeleted && p.IsActive
            orderby p.PermissionCode
            select p.PermissionCode;

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetPermissionCodesForRolesAsync(int accountId, IReadOnlyList<int> roleIds, CancellationToken ct)
    {
        var ids = roleIds.ToArray();

        var query =
            from rp in _db.RolePermissions.AsNoTracking()
            join p in _db.Permissions.AsNoTracking() on rp.PermissionId equals p.PermissionId
            where rp.AccountId == accountId && ids.Contains(rp.RoleId) && !rp.IsDeleted && rp.IsActive
            where !p.IsDeleted && p.IsActive
            select p.PermissionCode;

        return await query.Distinct().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<int>> FilterExistingAsync(int accountId, IReadOnlyList<int> roleIds, CancellationToken ct)
    {
        var ids = roleIds.ToArray();

        var query =
            from r in _db.Roles.AsNoTracking()
            where r.AccountId == accountId && ids.Contains(r.RoleId) && !r.IsDeleted && r.IsActive
            select r.RoleId;

        return await query.ToListAsync(ct);
    }

    public async Task<bool> CodeExistsAsync(int accountId, string roleCode, int? excludeRoleId, CancellationToken ct)
    {
        var query =
            from r in _db.Roles.AsNoTracking()
            where r.AccountId == accountId && r.RoleCode == roleCode && !r.IsDeleted
            where excludeRoleId == null || r.RoleId != excludeRoleId
            select r.RoleId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CountUsersAsync(int accountId, int roleId, CancellationToken ct)
    {
        var query =
            from ur in _db.UserRoles.AsNoTracking()
            where ur.AccountId == accountId && ur.RoleId == roleId && !ur.IsDeleted && ur.IsActive
            select ur.UserRoleId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, RoleWrite write, int actingUserId, CancellationToken ct)
    {
        var role = new Role
        {
            AccountId = accountId,
            BranchId = 0,
            RoleCode = write.RoleCode,
            Name = write.Name,
            NameBn = write.NameBn,
            Description = write.Description,
            IsSystemRole = false,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);

        return role.RoleId;
    }

    public async Task<bool> UpdateAsync(int accountId, int roleId, RoleWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from r in _db.Roles
            where r.AccountId == accountId && r.RoleId == roleId && !r.IsDeleted
            select r;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(r => r.Name, write.Name)
                .SetProperty(r => r.NameBn, write.NameBn)
                .SetProperty(r => r.Description, write.Description)
                .SetProperty(r => r.IsActive, write.IsActive)
                .SetProperty(r => r.UpdatedAt, now)
                .SetProperty(r => r.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int roleId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from r in _db.Roles
            where r.AccountId == accountId && r.RoleId == roleId && !r.IsDeleted
            select r;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(r => r.IsDeleted, true)
                .SetProperty(r => r.IsActive, false)
                .SetProperty(r => r.UpdatedAt, now)
                .SetProperty(r => r.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task ReplacePermissionsAsync(int accountId, int roleId, IReadOnlyList<int> permissionIds, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var existing =
            from rp in _db.RolePermissions
            where rp.AccountId == accountId && rp.RoleId == roleId && !rp.IsDeleted
            select rp;

        await existing.ExecuteUpdateAsync(
            s => s
                .SetProperty(rp => rp.IsDeleted, true)
                .SetProperty(rp => rp.IsActive, false)
                .SetProperty(rp => rp.UpdatedAt, now)
                .SetProperty(rp => rp.UpdatedBy, (int?)actingUserId),
            ct);

        foreach (var permissionId in permissionIds)
        {
            _db.RolePermissions.Add(new RolePermission
            {
                AccountId = accountId,
                BranchId = 0,
                RoleId = roleId,
                PermissionId = permissionId,
                IsActive = true,
                CreatedBy = actingUserId,
            });
        }

        await _db.SaveChangesAsync(ct);
    }
}
