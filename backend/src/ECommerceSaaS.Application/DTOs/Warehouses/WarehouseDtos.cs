namespace ECommerceSaaS.Application.DTOs.Warehouses;

public sealed record WarehouseResponse
{
    public required int WarehouseId { get; init; }
    public required int BranchId { get; init; }
    public required string BranchName { get; init; }
    public string? BranchNameBn { get; init; }
    public required string WarehouseCode { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? CountryCode { get; init; }
    public required bool IsDefault { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record CreateWarehouseRequest
{
    public int BranchId { get; init; }
    public string WarehouseCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? CountryCode { get; init; }
    public bool IsDefault { get; init; }
}

public sealed record UpdateWarehouseRequest
{
    public string WarehouseCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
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
