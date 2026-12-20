namespace ECommerceSaaS.Application.DTOs.Catalog;


public sealed record CategoryResponse
{
    public required int CategoryId { get; init; }
    public required int ParentCategoryId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public string? ImageUrl { get; init; }
    public required int SortOrder { get; init; }
    public required bool IsActive { get; init; }
    public required bool IsShared { get; init; }
}

public sealed record CategoryTreeResponse
{
    public required CategoryResponse Category { get; init; }
    public required IReadOnlyList<CategoryResponse> Children { get; init; }
}

public sealed record CreateCategoryRequest
{
    public int ParentCategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public string? ImageUrl { get; init; }
    public int SortOrder { get; init; }
}

public sealed record UpdateCategoryRequest
{
    public int ParentCategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
    public string? DescriptionBn { get; init; }
    public string? ImageUrl { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record SetCategoryActiveRequest
{
    public required bool IsActive { get; init; }
}

public sealed record BrandResponse
{
    public required int BrandId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public string? LogoUrl { get; init; }
    public required bool IsActive { get; init; }
    public required bool IsShared { get; init; }
}

public sealed record CreateBrandRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
    public string? LogoUrl { get; init; }
}

public sealed record UpdateBrandRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
    public string? LogoUrl { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record UnitResponse
{
    public required int UnitId { get; init; }
    public required string Name { get; init; }
    public string? NameBn { get; init; }
    public required string ShortName { get; init; }
    public string? ShortNameBn { get; init; }
    public required byte DecimalPlaces { get; init; }
    public required bool IsActive { get; init; }
    public required bool IsShared { get; init; }
}

public sealed record CreateUnitRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string ShortName { get; init; } = string.Empty;
    public string? ShortNameBn { get; init; }
    public byte DecimalPlaces { get; init; }
}

public sealed record UpdateUnitRequest
{
    public string Name { get; init; } = string.Empty;
    public string? NameBn { get; init; }
    public string ShortName { get; init; } = string.Empty;
    public string? ShortNameBn { get; init; }
    public byte DecimalPlaces { get; init; }
    public bool IsActive { get; init; } = true;
}
