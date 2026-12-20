using ECommerceSaaS.Shared.Constants;

namespace ECommerceSaaS.Application.DTOs.Auth;


public sealed record LoginRequest
{
    public string AccountCode { get; init; } = string.Empty;

    public string UserNameOrEmail { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}

public sealed record RegisterRequest
{
    public string AccountCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string Password { get; init; } = string.Empty;
}

public sealed record GoogleSignInRequest
{
    public string AccountCode { get; init; } = string.Empty;
    public string IdToken { get; init; } = string.Empty;
}

public sealed record SetPhoneRequest
{
    public string Phone { get; init; } = string.Empty;
}

public sealed record VerifyCodeRequest
{
    public string Code { get; init; } = string.Empty;
}

public sealed record RefreshTokenRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed record SwitchBranchRequest
{
    public int BranchId { get; init; }
}

public sealed record ChangePasswordRequest
{
    public string CurrentPassword { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
}

public sealed record RegisterDeviceRequest
{
    public string Token { get; init; } = string.Empty;
    public string Platform { get; init; } = "android";
    public string Language { get; init; } = "en";
    public string Sound { get; init; } = PushSounds.Default;
}

public sealed record ForgetDeviceRequest
{
    public string Token { get; init; } = string.Empty;
}
