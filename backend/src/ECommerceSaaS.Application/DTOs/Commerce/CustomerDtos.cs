namespace ECommerceSaaS.Application.DTOs.Commerce;


public sealed record CustomerResponse
{
    public int CustomerId { get; init; }
    public int UserId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public byte CustomerType { get; init; }
    public decimal Balance { get; init; }
    public bool EmailInvoices { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public IReadOnlyList<AddressResponse> Addresses { get; init; } = [];
}

public sealed record SaveCustomerRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public byte CustomerType { get; init; } = 1;
    public bool IsActive { get; init; } = true;
}

public sealed record AddressResponse
{
    public int AddressId { get; init; }
    public string Label { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string AddressLine1 { get; init; } = string.Empty;
    public string? AddressLine2 { get; init; }
    public string? Area { get; init; }
    public string City { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public bool IsDefaultShipping { get; init; }
    public bool IsDefaultBilling { get; init; }
}

public sealed record SaveAddressRequest
{
    public string Label { get; init; } = "Home";
    public string RecipientName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string AddressLine1 { get; init; } = string.Empty;
    public string? AddressLine2 { get; init; }
    public string? Area { get; init; }
    public string City { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public bool IsDefaultShipping { get; init; } = true;
    public bool IsDefaultBilling { get; init; }
}

public sealed record EmailInvoicesRequest
{
    public bool Enabled { get; init; }
}
