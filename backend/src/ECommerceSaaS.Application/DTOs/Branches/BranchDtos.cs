namespace ECommerceSaaS.Application.DTOs.Branches;

public sealed record BranchResponse
{
    public required int BranchId { get; init; }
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
    public required bool IsDefault { get; init; }
    public required bool IsActive { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
}

/// <summary>Where the shop stands on the map; both null takes it off the map.</summary>
public sealed record SetBranchLocationRequest
{
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
}

public sealed record CreateBranchRequest
{
    public string BranchCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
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
}

public sealed record UpdateBranchRequest
{
    public string BranchCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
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
