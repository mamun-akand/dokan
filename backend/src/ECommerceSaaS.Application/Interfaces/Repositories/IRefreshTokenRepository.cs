using ECommerceSaaS.Application.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    Task<long> CreateAsync(NewRefreshToken token, CancellationToken ct);

    Task<StoredRefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct);

    Task RotateAsync(long refreshTokenId, string replacedByTokenHash, DateTime nowUtc, string? ip, CancellationToken ct);

    Task<int> RevokeAllForUserAsync(int accountId, int userId, DateTime nowUtc, string? ip, CancellationToken ct);

    Task RevokeAsync(long refreshTokenId, DateTime nowUtc, string? ip, CancellationToken ct);
}
