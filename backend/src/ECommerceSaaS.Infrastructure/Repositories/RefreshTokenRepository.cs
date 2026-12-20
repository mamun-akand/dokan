using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;

    public RefreshTokenRepository(AppDbContext db) => _db = db;

    public async Task<long> CreateAsync(NewRefreshToken token, CancellationToken ct)
    {
        var row = new RefreshToken
        {
            AccountId = token.AccountId,
            BranchId = token.BranchId,
            UserId = token.UserId,
            TokenHash = token.TokenHash,
            ExpiresAt = token.ExpiresAt,
            CreatedByIp = token.CreatedByIp,
        };

        _db.RefreshTokens.Add(row);
        await _db.SaveChangesAsync(ct);

        return row.RefreshTokenId;
    }

    public async Task<StoredRefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct)
    {
        var query =
            from t in _db.RefreshTokens.AsNoTracking()
            where t.TokenHash == tokenHash
            select new StoredRefreshToken(t.RefreshTokenId, t.AccountId, t.BranchId, t.UserId, t.TokenHash, t.ExpiresAt, t.RevokedAt);

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task RotateAsync(long refreshTokenId, string replacedByTokenHash, DateTime nowUtc, string? ip, CancellationToken ct)
    {
        var rows =
            from t in _db.RefreshTokens
            where t.RefreshTokenId == refreshTokenId && t.RevokedAt == null
            select t;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(t => t.RevokedAt, nowUtc)
                .SetProperty(t => t.ReplacedByTokenHash, replacedByTokenHash)
                .SetProperty(t => t.RevokedByIp, ip),
            ct);
    }

    public async Task<int> RevokeAllForUserAsync(int accountId, int userId, DateTime nowUtc, string? ip, CancellationToken ct)
    {
        var rows =
            from t in _db.RefreshTokens
            where t.AccountId == accountId && t.UserId == userId && t.RevokedAt == null
            select t;

        return await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(t => t.RevokedAt, nowUtc)
                .SetProperty(t => t.RevokedByIp, ip),
            ct);
    }

    public async Task RevokeAsync(long refreshTokenId, DateTime nowUtc, string? ip, CancellationToken ct)
    {
        var rows =
            from t in _db.RefreshTokens
            where t.RefreshTokenId == refreshTokenId && t.RevokedAt == null
            select t;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(t => t.RevokedAt, nowUtc)
                .SetProperty(t => t.RevokedByIp, ip),
            ct);
    }
}
