using FluentValidation;

namespace ECommerceSaaS.Application.Validators;

internal static class PasswordRules
{
    public const int MinimumLength = 8;

    public const int MaximumLength = 128;

    public static IRuleBuilderOptions<T, string> Password<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Password is required")
            .MinimumLength(MinimumLength).WithMessage($"Password must be at least {MinimumLength} characters")
            .MaximumLength(MaximumLength).WithMessage($"Password must be at most {MaximumLength} characters")
            .Must(p => p.Any(char.IsLetter)).WithMessage("Password must contain a letter")
            .Must(p => p.Any(char.IsDigit)).WithMessage("Password must contain a digit");
}
