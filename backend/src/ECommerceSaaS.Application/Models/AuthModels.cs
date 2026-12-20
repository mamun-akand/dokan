namespace ECommerceSaaS.Application.Models;

public sealed record AccountAuthInfo(int AccountId, string Name, string? NameBn, string CurrencyCode, bool IsActive, string? Phone = null);

public sealed record UserCredentials
{
    public required int UserId { get; init; }
    public required int AccountId { get; init; }
    public required int HomeBranchId { get; init; }
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public required string FullName { get; init; }
    public required string PasswordHash { get; init; }
    public required Guid SecurityStamp { get; init; }
    public required byte UserType { get; init; }
    public required bool IsActive { get; init; }
    public required int AccessFailedCount { get; init; }
    public DateTime? LockoutEndAt { get; init; }
}

public sealed record UserSecurityState(
    int UserId,
    int AccountId,
    int HomeBranchId,
    byte UserType,
    Guid SecurityStamp,
    bool IsActive);

public sealed record BranchGrant(int BranchId, bool IsDefault);

public sealed record AccessTokenRequest
{
    public required int AccountId { get; init; }
    public required int UserId { get; init; }
    public required int BranchId { get; init; }
    public required byte UserType { get; init; }
    public required Guid SecurityStamp { get; init; }
    public required bool HasAllBranches { get; init; }
    public required IReadOnlyCollection<int> AllowedBranchIds { get; init; }
    public required IReadOnlyCollection<string> Permissions { get; init; }
    public required IReadOnlyCollection<string> RoleCodes { get; init; }
}

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public sealed record StoredRefreshToken(
    long RefreshTokenId,
    int AccountId,
    int BranchId,
    int UserId,
    string TokenHash,
    DateTime ExpiresAt,
    DateTime? RevokedAt);

public sealed record NewRefreshToken(
    int AccountId,
    int BranchId,
    int UserId,
    string TokenHash,
    DateTime ExpiresAt,
    string? CreatedByIp);

public enum PasswordVerification
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}
