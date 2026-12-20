using ECommerceSaaS.Application.DTOs.Catalog;
using FluentValidation;

namespace ECommerceSaaS.Application.Validators;


public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameBn).MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.DescriptionBn).MaximumLength(500);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.ParentCategoryId).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameBn).MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.DescriptionBn).MaximumLength(500);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.ParentCategoryId).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateBrandRequestValidator : AbstractValidator<CreateBrandRequest>
{
    public CreateBrandRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameBn).MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.LogoUrl).MaximumLength(500);
    }
}

public sealed class UpdateBrandRequestValidator : AbstractValidator<UpdateBrandRequest>
{
    public UpdateBrandRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameBn).MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.LogoUrl).MaximumLength(500);
    }
}

public sealed class CreateUnitRequestValidator : AbstractValidator<CreateUnitRequest>
{
    public CreateUnitRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NameBn).MaximumLength(100);
        RuleFor(x => x.ShortName).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ShortNameBn).MaximumLength(20);
        RuleFor(x => x.DecimalPlaces).LessThanOrEqualTo((byte)4).WithMessage("Decimal places must be 4 or fewer");
    }
}

public sealed class UpdateUnitRequestValidator : AbstractValidator<UpdateUnitRequest>
{
    public UpdateUnitRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NameBn).MaximumLength(100);
        RuleFor(x => x.ShortName).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ShortNameBn).MaximumLength(20);
        RuleFor(x => x.DecimalPlaces).LessThanOrEqualTo((byte)4).WithMessage("Decimal places must be 4 or fewer");
    }
}

public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.NameBn).MaximumLength(250);
        RuleFor(x => x.Sku).MaximumLength(100);
        RuleFor(x => x.Barcode).MaximumLength(100);
        RuleFor(x => x.ShortDescription).MaximumLength(500);
        RuleFor(x => x.ShortDescriptionBn).MaximumLength(500);
        RuleFor(x => x.PrimaryImageUrl).MaximumLength(500);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Mrp).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxPercentage).InclusiveBetween(0, 100);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateItemRequestValidator : AbstractValidator<UpdateItemRequest>
{
    public UpdateItemRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.NameBn).MaximumLength(250);
        RuleFor(x => x.Sku).MaximumLength(100);
        RuleFor(x => x.Barcode).MaximumLength(100);
        RuleFor(x => x.ShortDescription).MaximumLength(500);
        RuleFor(x => x.ShortDescriptionBn).MaximumLength(500);
        RuleFor(x => x.PrimaryImageUrl).MaximumLength(500);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Mrp).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxPercentage).InclusiveBetween(0, 100);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateVariantRequestValidator : AbstractValidator<CreateVariantRequest>
{
    public CreateVariantRequestValidator()
    {
        RuleFor(x => x.VariantName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.VariantNameBn).MaximumLength(250);
        RuleFor(x => x.Sku).MaximumLength(100);
        RuleFor(x => x.Barcode).MaximumLength(100);
        RuleFor(x => x.Attribute1Name).MaximumLength(50);
        RuleFor(x => x.Attribute1Value).MaximumLength(100);
        RuleFor(x => x.Attribute2Name).MaximumLength(50);
        RuleFor(x => x.Attribute2Value).MaximumLength(100);
        RuleFor(x => x.Attribute3Name).MaximumLength(50);
        RuleFor(x => x.Attribute3Value).MaximumLength(100);
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0).When(x => x.SellingPrice.HasValue);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0).When(x => x.PurchasePrice.HasValue);
    }
}

public sealed class AddItemImageRequestValidator : AbstractValidator<AddItemImageRequest>
{
    public AddItemImageRequestValidator()
    {
        RuleFor(x => x.ImageUrl).NotEmpty().MaximumLength(500);
        RuleFor(x => x.AltText).MaximumLength(200);
        RuleFor(x => x.VariantId).GreaterThanOrEqualTo(0);
    }
}

public sealed class SetBranchPriceRequestValidator : AbstractValidator<SetBranchPriceRequest>
{
    public SetBranchPriceRequestValidator()
    {
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0).When(x => x.PurchasePrice.HasValue);
        RuleFor(x => x.VariantId).GreaterThanOrEqualTo(0);

        RuleFor(x => x.EffectiveTo)
            .GreaterThan(x => x.EffectiveFrom)
            .When(x => x.EffectiveFrom.HasValue && x.EffectiveTo.HasValue)
            .WithMessage("The end of the price window must be after its start");
    }
}
