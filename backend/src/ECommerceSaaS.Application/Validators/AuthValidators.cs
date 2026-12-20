using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Application.DTOs.Auth;
using FluentValidation;

namespace ECommerceSaaS.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.UserNameOrEmail).NotEmpty().MaximumLength(256);

        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x).Must(x => !string.IsNullOrWhiteSpace(x.Email) || !string.IsNullOrWhiteSpace(x.Phone))
            .WithName("email").WithMessage("An email or a phone number is required");
        RuleFor(x => x.Password).Password();
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator() => RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(200);
}

public sealed class SwitchBranchRequestValidator : AbstractValidator<SwitchBranchRequest>
{
    public SwitchBranchRequestValidator() =>
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Select a branch");
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).Password()
            .NotEqual(x => x.CurrentPassword).WithMessage("The new password must be different");
    }
}

public sealed class GoogleSignInRequestValidator : AbstractValidator<GoogleSignInRequest>
{
    public GoogleSignInRequestValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(4000);
    }
}

public sealed class SetPhoneRequestValidator : AbstractValidator<SetPhoneRequest>
{
    public SetPhoneRequestValidator() => RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
}

public sealed class VerifyCodeRequestValidator : AbstractValidator<VerifyCodeRequest>
{
    public VerifyCodeRequestValidator() => RuleFor(x => x.Code).NotEmpty().Length(6);
}

public sealed class RegisterDeviceRequestValidator : AbstractValidator<RegisterDeviceRequest>
{
    public RegisterDeviceRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(400);
        RuleFor(x => x.Platform).NotEmpty().Must(DevicePlatforms.IsValid).WithMessage("Platform must be android, android-ring, ios or web");
        RuleFor(x => x.Language).NotEmpty().Must(l => l is "en" or "bn").WithMessage("Language must be en or bn");
        RuleFor(x => x.Sound).NotEmpty().Must(PushSounds.IsValid).WithMessage("Sound must be one of the known sounds or off");
    }
}

public sealed class ForgetDeviceRequestValidator : AbstractValidator<ForgetDeviceRequest>
{
    public ForgetDeviceRequestValidator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(400);
}
