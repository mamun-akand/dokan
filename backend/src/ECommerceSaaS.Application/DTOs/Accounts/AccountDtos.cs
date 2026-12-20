namespace ECommerceSaaS.Application.DTOs.Accounts;

public sealed record AccountResponse
{
    public required int AccountId { get; init; }
    public required string AccountCode { get; init; }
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
    public required string CurrencyCode { get; init; }
    public required string TimeZoneId { get; init; }
    public string? LogoUrl { get; init; }
    public required bool IsActive { get; init; }
}

public sealed record UpdateAccountRequest
{
    public string Name { get; init; } = string.Empty;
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
    public string TimeZoneId { get; init; } = "Asia/Dhaka";
}
