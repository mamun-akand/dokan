namespace ECommerceSaaS.Application.DTOs.Roles;

public sealed record RoleResponse
{
    public required int RoleId { get; init; }
    public required string RoleCode { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? Description { get; init; }
    public required bool IsSystemRole { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record RoleDetailResponse
{
    public required RoleResponse Role { get; init; }
    public required IReadOnlyList<string> PermissionCodes { get; init; }
}

public sealed record CreateRoleRequest
{
    public string RoleCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> PermissionCodes { get; init; } = [];
}

public sealed record UpdateRoleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
    public IReadOnlyList<string> PermissionCodes { get; init; } = [];
}

public sealed record PermissionResponse
{
    public required int PermissionId { get; init; }
    public required string PermissionCode { get; init; }
    public required string Module { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? Description { get; init; }
}
