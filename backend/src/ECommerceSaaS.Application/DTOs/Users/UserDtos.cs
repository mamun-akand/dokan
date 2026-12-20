namespace ECommerceSaaS.Application.DTOs.Users;

public sealed record UserResponse
{
    public required int UserId { get; init; }
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public required string FullName { get; init; }
    public required int HomeBranchId { get; init; }
    public required string UserType { get; init; }
    public required bool IsActive { get; init; }
    public DateTime? LastLoginAt { get; init; }
}

public sealed record UserDetailResponse
{
    public required UserResponse User { get; init; }
    public required IReadOnlyList<int> RoleIds { get; init; }
    public required IReadOnlyList<string> RoleCodes { get; init; }
    public required IReadOnlyList<int> BranchIds { get; init; }
    public required bool HasAllBranches { get; init; }
    public int? DefaultBranchId { get; init; }
}

public sealed record CreateUserRequest
{
    public string UserName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public int HomeBranchId { get; init; }
}

public sealed record UpdateUserRequest
{
    public string UserName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string FullName { get; init; } = string.Empty;
    public int HomeBranchId { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record AssignBranchesRequest
{
    public bool AllBranches { get; init; }
    public IReadOnlyList<int> BranchIds { get; init; } = [];
    public int? DefaultBranchId { get; init; }
}

public sealed record AssignRolesRequest
{
    public IReadOnlyList<int> RoleIds { get; init; } = [];
}
