using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class DeviceTokenRepository : IDeviceTokenRepository
{
    private readonly AppDbContext _db;

    public DeviceTokenRepository(AppDbContext db) => _db = db;

    public async Task UpsertAsync(int accountId, int userId, string token, string platform, string language, string sound, DateTime nowUtc, CancellationToken ct)
    {
        var existing =
            from d in _db.DeviceTokens
            where d.Token == token
            select d;

        var updated = await existing.ExecuteUpdateAsync(
            s => s
                .SetProperty(d => d.AccountId, accountId)
                .SetProperty(d => d.UserId, userId)
                .SetProperty(d => d.Platform, platform)
                .SetProperty(d => d.Language, language)
                .SetProperty(d => d.Sound, sound)
                .SetProperty(d => d.LastSeenAt, nowUtc),
            ct);

        if (updated > 0)
        {
            return;
        }

        _db.DeviceTokens.Add(new DeviceToken
        {
            AccountId = accountId,
            UserId = userId,
            Token = token,
            Platform = platform,
            Language = language,
            Sound = sound,
            CreatedAt = nowUtc,
            LastSeenAt = nowUtc,
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(int accountId, int userId, string token, CancellationToken ct)
    {
        var rows =
            from d in _db.DeviceTokens
            where d.AccountId == accountId && d.UserId == userId && d.Token == token
            select d;

        await rows.ExecuteDeleteAsync(ct);
    }

    public async Task RemoveTokensAsync(IReadOnlyList<string> tokens, CancellationToken ct)
    {
        var dead = tokens.ToArray();

        var rows =
            from d in _db.DeviceTokens
            where dead.Contains(d.Token)
            select d;

        await rows.ExecuteDeleteAsync(ct);
    }

    public async Task<IReadOnlyList<DeviceRecipient>> ForNewOrderAsync(int accountId, int branchId, int excludeUserId, CancellationToken ct)
    {
        var canSeeOrders =
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.RoleId
            join rp in _db.RolePermissions.AsNoTracking() on r.RoleId equals rp.RoleId
            join p in _db.Permissions.AsNoTracking() on rp.PermissionId equals p.PermissionId
            where ur.AccountId == accountId && !ur.IsDeleted && ur.IsActive
            where r.AccountId == accountId && !r.IsDeleted && r.IsActive
            where rp.AccountId == accountId && !rp.IsDeleted && rp.IsActive
            where !p.IsDeleted && p.IsActive && p.PermissionCode == CommercePermissions.OrderRead
            select ur.UserId;

        var inBranch =
            from ub in _db.UserBranches.AsNoTracking()
            where ub.AccountId == accountId && !ub.IsDeleted && ub.IsActive
            where ub.BranchId == 0 || ub.BranchId == branchId
            select ub.UserId;

        var query =
            from d in _db.DeviceTokens.AsNoTracking()
            join u in _db.Users.AsNoTracking() on d.UserId equals u.UserId
            where d.AccountId == accountId && d.UserId != excludeUserId
            where u.AccountId == accountId && !u.IsDeleted && u.IsActive && u.UserType == UserTypes.Staff
            where canSeeOrders.Contains(d.UserId) && inBranch.Contains(d.UserId)
            select new DeviceRecipient(d.UserId, d.Token, d.Language, d.Sound, d.Platform);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeviceRecipient>> ForUserAsync(int accountId, int userId, CancellationToken ct)
    {
        if (userId <= 0)
        {
            return [];
        }

        var query =
            from d in _db.DeviceTokens.AsNoTracking()
            where d.AccountId == accountId && d.UserId == userId
            select new DeviceRecipient(d.UserId, d.Token, d.Language, d.Sound, d.Platform);

        return await query.ToListAsync(ct);
    }
}
