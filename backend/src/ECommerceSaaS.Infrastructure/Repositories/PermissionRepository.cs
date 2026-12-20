using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class PermissionRepository : IPermissionRepository
{
    private readonly AppDbContext _db;

    public PermissionRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<PermissionResponse>> ListAsync(CancellationToken ct)
    {
        var query =
            from p in _db.Permissions.AsNoTracking()
            where !p.IsDeleted && p.IsActive
            orderby p.Module, p.PermissionCode
            select new PermissionResponse
            {
                PermissionId = p.PermissionId,
                PermissionCode = p.PermissionCode,
                Module = p.Module,
                Name = p.Name,
                NameBn = p.NameBn,
                Description = p.Description,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> ResolveIdsAsync(IReadOnlyList<string> codes, CancellationToken ct)
    {
        var wanted = codes.ToArray();

        var query =
            from p in _db.Permissions.AsNoTracking()
            where wanted.Contains(p.PermissionCode) && !p.IsDeleted && p.IsActive
            select new { p.PermissionCode, p.PermissionId };

        var found = await query.ToListAsync(ct);

        return found.ToDictionary(p => p.PermissionCode, p => p.PermissionId, StringComparer.Ordinal);
    }
}
