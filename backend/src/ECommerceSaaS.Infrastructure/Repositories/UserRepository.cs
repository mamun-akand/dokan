using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db) => _db = db;

    public async Task<UserCredentials?> GetCredentialsAsync(int accountId, string userNameOrEmail, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && !u.IsDeleted
            where u.UserName == userNameOrEmail || u.Email == userNameOrEmail || u.Phone == userNameOrEmail
            select new UserCredentials
            {
                UserId = u.UserId,
                AccountId = u.AccountId,
                HomeBranchId = u.BranchId,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                FullName = u.FullName,
                PasswordHash = u.PasswordHash,
                SecurityStamp = u.SecurityStamp,
                UserType = u.UserType,
                IsActive = u.IsActive,
                AccessFailedCount = u.AccessFailedCount,
                LockoutEndAt = u.LockoutEndAt,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<UserCredentials?> GetCredentialsByIdAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select new UserCredentials
            {
                UserId = u.UserId,
                AccountId = u.AccountId,
                HomeBranchId = u.BranchId,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                FullName = u.FullName,
                PasswordHash = u.PasswordHash,
                SecurityStamp = u.SecurityStamp,
                UserType = u.UserType,
                IsActive = u.IsActive,
                AccessFailedCount = u.AccessFailedCount,
                LockoutEndAt = u.LockoutEndAt,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<UserSecurityState?> GetSecurityStateAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select new UserSecurityState(u.UserId, u.AccountId, u.BranchId, u.UserType, u.SecurityStamp, u.IsActive);

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task RecordLoginSuccessAsync(int accountId, int userId, DateTime nowUtc, CancellationToken ct)
    {
        var rows =
            from u in _db.Users
            where u.AccountId == accountId && u.UserId == userId
            select u;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.LastLoginAt, nowUtc)
                .SetProperty(u => u.AccessFailedCount, 0)
                .SetProperty(u => u.LockoutEndAt, (DateTime?)null),
            ct);
    }

    public async Task<int> RecordLoginFailureAsync(int accountId, int userId, int maxAttempts, TimeSpan lockoutDuration, DateTime nowUtc, CancellationToken ct)
    {
        var lockoutEnd = nowUtc.Add(lockoutDuration);

        var rows =
            from u in _db.Users
            where u.AccountId == accountId && u.UserId == userId
            select u;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount + 1)
                .SetProperty(u => u.LockoutEndAt, u => u.AccessFailedCount + 1 >= maxAttempts ? lockoutEnd : u.LockoutEndAt),
            ct);

        var counts =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.UserId == userId
            select u.AccessFailedCount;

        return await counts.FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<BranchGrant>> GetBranchGrantsAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from ub in _db.UserBranches.AsNoTracking()
            where ub.AccountId == accountId && ub.UserId == userId && !ub.IsDeleted && ub.IsActive
            orderby ub.BranchId
            select new BranchGrant(ub.BranchId, ub.IsDefault);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetPermissionCodesAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.RoleId
            join rp in _db.RolePermissions.AsNoTracking() on r.RoleId equals rp.RoleId
            join p in _db.Permissions.AsNoTracking() on rp.PermissionId equals p.PermissionId
            where ur.AccountId == accountId && ur.UserId == userId && !ur.IsDeleted && ur.IsActive
            where r.AccountId == accountId && !r.IsDeleted && r.IsActive
            where rp.AccountId == accountId && !rp.IsDeleted && rp.IsActive
            where !p.IsDeleted && p.IsActive
            select p.PermissionCode;

        return await query.Distinct().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetRoleCodesAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.RoleId
            where ur.AccountId == accountId && ur.UserId == userId && !ur.IsDeleted && ur.IsActive
            where r.AccountId == accountId && !r.IsDeleted && r.IsActive
            orderby r.RoleCode
            select r.RoleCode;

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<int>> GetRoleIdsAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from ur in _db.UserRoles.AsNoTracking()
            where ur.AccountId == accountId && ur.UserId == userId && !ur.IsDeleted && ur.IsActive
            orderby ur.RoleId
            select ur.RoleId;

        return await query.ToListAsync(ct);
    }

    public async Task<PagedResult<UserResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search;

        var rows =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && !u.IsDeleted
            where term == null || u.FullName.Contains(term) || u.UserName.Contains(term) || (u.Email != null && u.Email.Contains(term)) || (u.Phone != null && u.Phone.Contains(term))
            select u;

        var total = await rows.CountAsync(ct);

        var ordered = (query.SortBy, query.IsDescending) switch
        {
            ("userName", false) => from u in rows orderby u.UserName select u,
            ("userName", true) => from u in rows orderby u.UserName descending select u,
            ("email", false) => from u in rows orderby u.Email select u,
            ("email", true) => from u in rows orderby u.Email descending select u,
            (_, true) => from u in rows orderby u.FullName descending select u,
            _ => from u in rows orderby u.FullName select u,
        };

        var page =
            from u in ordered.Skip(query.Skip).Take(query.SafePageSize)
            select new { u.UserId, u.UserName, u.Email, u.Phone, u.FullName, u.BranchId, u.UserType, u.IsActive, u.LastLoginAt };

        var found = await page.ToListAsync(ct);

        var items = found
            .Select(u => new UserResponse
            {
                UserId = u.UserId,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                FullName = u.FullName,
                HomeBranchId = u.BranchId,
                UserType = UserTypes.ToName(u.UserType),
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
            })
            .ToList();

        return PagedResult<UserResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<UserResponse?> GetAsync(int accountId, int userId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select new { u.UserId, u.UserName, u.Email, u.Phone, u.FullName, u.BranchId, u.UserType, u.IsActive, u.LastLoginAt };

        var found = await query.FirstOrDefaultAsync(ct);

        if (found is null)
        {
            return null;
        }

        return new UserResponse
        {
            UserId = found.UserId,
            UserName = found.UserName,
            Email = found.Email,
            Phone = found.Phone,
            FullName = found.FullName,
            HomeBranchId = found.BranchId,
            UserType = UserTypes.ToName(found.UserType),
            IsActive = found.IsActive,
            LastLoginAt = found.LastLoginAt,
        };
    }

    public async Task<bool> UserNameExistsAsync(int accountId, string userName, int? excludeUserId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.UserName == userName && !u.IsDeleted
            where excludeUserId == null || u.UserId != excludeUserId
            select u.UserId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> EmailExistsAsync(int accountId, string email, int? excludeUserId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.Email == email && !u.IsDeleted
            where excludeUserId == null || u.UserId != excludeUserId
            select u.UserId;

        return await query.AnyAsync(ct);
    }


    public async Task<bool> PhoneExistsAsync(int accountId, string phone, int? excludeUserId, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.Phone == phone && !u.IsDeleted
            where excludeUserId == null || u.UserId != excludeUserId
            select u.UserId;

        return await query.AnyAsync(ct);
    }

    public async Task<UserCredentials?> GetCredentialsByEmailAsync(int accountId, string email, CancellationToken ct)
    {
        var query =
            from u in _db.Users.AsNoTracking()
            where u.AccountId == accountId && u.Email == email && !u.IsDeleted
            select u.UserId;

        var userId = await query.FirstOrDefaultAsync(ct);

        return userId == 0 ? null : await GetCredentialsByIdAsync(accountId, userId, ct);
    }

    public Task SetPhoneAsync(int accountId, int userId, string phone, CancellationToken ct) =>
        (from u in _db.Users where u.AccountId == accountId && u.UserId == userId select u)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Phone, phone).SetProperty(u => u.UpdatedAt, DateTime.UtcNow), ct);

    public Task SetEmailConfirmedAsync(int accountId, int userId, CancellationToken ct) =>
        (from u in _db.Users where u.AccountId == accountId && u.UserId == userId select u)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsEmailConfirmed, true).SetProperty(u => u.UpdatedAt, DateTime.UtcNow), ct);

    public async Task StoreVerificationCodeAsync(int accountId, int userId, byte channel, string target, string code, DateTime expiresAt, CancellationToken ct)
    {
        await (from c in _db.VerificationCodes where c.AccountId == accountId && c.UserId == userId && c.Channel == channel && c.ConsumedAt == null select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ConsumedAt, DateTime.UtcNow), ct);

        _db.VerificationCodes.Add(new VerificationCode
        {
            AccountId = accountId,
            UserId = userId,
            Channel = channel,
            Target = target,
            Code = code,
            ExpiresAt = expiresAt,
        });

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task<bool> ConsumeVerificationCodeAsync(int accountId, int userId, byte channel, string code, DateTime nowUtc, CancellationToken ct)
    {
        var live =
            from c in _db.VerificationCodes
            where c.AccountId == accountId && c.UserId == userId && c.Channel == channel
            where c.ConsumedAt == null && c.ExpiresAt > nowUtc && c.Attempts < 5
            select c;

        var matched = await live.Where(c => c.Code == code).ExecuteUpdateAsync(s => s.SetProperty(c => c.ConsumedAt, nowUtc), ct) > 0;

        if (!matched)
        {
            await live.ExecuteUpdateAsync(s => s.SetProperty(c => c.Attempts, c => c.Attempts + 1), ct);
        }

        return matched;
    }

    public async Task<int> CreateAsync(int accountId, NewUser user, int actingUserId, CancellationToken ct)
    {
        var row = new User
        {
            AccountId = accountId,
            BranchId = user.User.HomeBranchId,
            UserName = user.User.UserName,
            Email = user.User.Email,
            Phone = user.User.Phone,
            FullName = user.User.FullName,
            PasswordHash = user.PasswordHash,
            SecurityStamp = Guid.NewGuid(),
            UserType = user.User.UserType,
            IsActive = user.User.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Users.Add(row);
        await _db.SaveChangesAsync(ct);

        return row.UserId;
    }

    public async Task<bool> UpdateAsync(int accountId, int userId, UserWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from u in _db.Users
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select u;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.UserName, write.UserName)
                .SetProperty(u => u.Email, write.Email)
                .SetProperty(u => u.Phone, write.Phone)
                .SetProperty(u => u.FullName, write.FullName)
                .SetProperty(u => u.BranchId, write.HomeBranchId)
                .SetProperty(u => u.IsActive, write.IsActive)
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int userId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from u in _db.Users
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select u;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.IsDeleted, true)
                .SetProperty(u => u.IsActive, false)
                .SetProperty(u => u.SecurityStamp, Guid.NewGuid())
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SetPasswordAsync(int accountId, int userId, string passwordHash, Guid newSecurityStamp, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from u in _db.Users
            where u.AccountId == accountId && u.UserId == userId && !u.IsDeleted
            select u;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.PasswordHash, passwordHash)
                .SetProperty(u => u.SecurityStamp, newSecurityStamp)
                .SetProperty(u => u.AccessFailedCount, 0)
                .SetProperty(u => u.LockoutEndAt, (DateTime?)null)
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task ReplaceBranchGrantsAsync(int accountId, int userId, IReadOnlyList<BranchGrant> grants, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var existing =
            from ub in _db.UserBranches
            where ub.AccountId == accountId && ub.UserId == userId && !ub.IsDeleted
            select ub;

        await existing.ExecuteUpdateAsync(
            s => s
                .SetProperty(ub => ub.IsDeleted, true)
                .SetProperty(ub => ub.IsActive, false)
                .SetProperty(ub => ub.UpdatedAt, now)
                .SetProperty(ub => ub.UpdatedBy, (int?)actingUserId),
            ct);

        foreach (var grant in grants)
        {
            _db.UserBranches.Add(new UserBranch
            {
                AccountId = accountId,
                UserId = userId,
                BranchId = grant.BranchId,
                IsDefault = grant.IsDefault,
                IsActive = true,
                CreatedBy = actingUserId,
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task ReplaceRolesAsync(int accountId, int userId, IReadOnlyList<int> roleIds, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var existing =
            from ur in _db.UserRoles
            where ur.AccountId == accountId && ur.UserId == userId && !ur.IsDeleted
            select ur;

        await existing.ExecuteUpdateAsync(
            s => s
                .SetProperty(ur => ur.IsDeleted, true)
                .SetProperty(ur => ur.IsActive, false)
                .SetProperty(ur => ur.UpdatedAt, now)
                .SetProperty(ur => ur.UpdatedBy, (int?)actingUserId),
            ct);

        foreach (var roleId in roleIds)
        {
            _db.UserRoles.Add(new UserRole
            {
                AccountId = accountId,
                BranchId = 0,
                UserId = userId,
                RoleId = roleId,
                IsActive = true,
                CreatedBy = actingUserId,
            });
        }

        await _db.SaveChangesAsync(ct);
    }
}
