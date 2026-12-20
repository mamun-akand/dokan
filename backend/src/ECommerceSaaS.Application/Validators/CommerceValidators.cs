using ECommerceSaaS.Application.DTOs.Commerce;
using FluentValidation;

namespace ECommerceSaaS.Application.Validators;

public sealed class QuoteLineValidator : AbstractValidator<QuoteLine>
{
    public QuoteLineValidator()
    {
        RuleFor(x => x.ItemId).GreaterThan(0);
        RuleFor(x => x.VariantId).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(9999);
    }
}

public sealed class QuoteCartRequestValidator : AbstractValidator<QuoteCartRequest>
{
    public QuoteCartRequestValidator()
    {
        RuleFor(x => x.Lines).NotNull().Must(l => l.Count <= 200).WithMessage("A basket can hold at most 200 lines");
        RuleForEach(x => x.Lines).SetValidator(new QuoteLineValidator());
        RuleFor(x => x.CouponCode).MaximumLength(50);
    }
}

public sealed class MergeCartRequestValidator : AbstractValidator<MergeCartRequest>
{
    public MergeCartRequestValidator()
    {
        RuleFor(x => x.Lines).NotNull().Must(l => l.Count <= 200).WithMessage("A basket can hold at most 200 lines");
        RuleForEach(x => x.Lines).SetValidator(new QuoteLineValidator());
    }
}

public sealed class ReturnOrderRequestValidator : AbstractValidator<ReturnOrderRequest>
{
    public ReturnOrderRequestValidator()
    {
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.RowId).GreaterThan(0);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
        RuleFor(x => x.Reason).MaximumLength(250);
    }
}

public sealed class CashPaymentRequestValidator : AbstractValidator<CashPaymentRequest>
{
    public CashPaymentRequestValidator() => RuleFor(x => x.Amount).GreaterThan(0).When(x => x.Amount.HasValue);
}
