namespace ECommerceSaaS.Application.Models;


public sealed record AccountUpdate
{
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? LegalName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? CountryCode { get; init; }
    public string? LogoUrl { get; init; }
    public required string TimeZoneId { get; init; }
}

public sealed record BranchWrite
{
    public required string BranchCode { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? CountryCode { get; init; }
    public bool IsDefault { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record WarehouseWrite
{
    public required int BranchId { get; init; }
    public required string WarehouseCode { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? CountryCode { get; init; }
    public bool IsDefault { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record UserWrite
{
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public required string FullName { get; init; }
    public required int HomeBranchId { get; init; }
    public required byte UserType { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record NewUser(UserWrite User, string PasswordHash);

public sealed record RoleWrite
{
    public required string RoleCode { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
