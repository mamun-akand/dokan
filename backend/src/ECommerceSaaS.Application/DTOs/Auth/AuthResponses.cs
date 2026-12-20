namespace ECommerceSaaS.Application.DTOs.Auth;

public sealed record AuthUserResponse(int UserId, string FullName, string Email, string? Phone, string UserType);

public sealed record AuthAccountResponse(int AccountId, string Name, string? NameBn, string CurrencyCode, string? Phone);

public sealed record AuthBranchResponse(
    int BranchId,
    string Name,
    string? NameBn,
    bool IsDefault,
    string? Address = null,
    string? City = null,
    string? Phone = null,
    decimal? Latitude = null,
    decimal? Longitude = null);

public sealed record AuthSessionResponse
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required AuthUserResponse User { get; init; }
    public required AuthAccountResponse Account { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public required IReadOnlyList<string> Permissions { get; init; }
    public required IReadOnlyList<AuthBranchResponse> Branches { get; init; }
    public required bool HasAllBranches { get; init; }
    public required int ActiveBranchId { get; init; }

    public VerificationResponse? Verification { get; init; }
}

public sealed record VerificationResponse
{
    public required string Channel { get; init; }
    public required string Target { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public string? DevCode { get; init; }
}

public sealed record CurrentUserResponse
{
    public required AuthUserResponse User { get; init; }
    public required AuthAccountResponse Account { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public required IReadOnlyList<string> Permissions { get; init; }
    public required IReadOnlyList<AuthBranchResponse> Branches { get; init; }
    public required bool HasAllBranches { get; init; }
    public required int ActiveBranchId { get; init; }
}
