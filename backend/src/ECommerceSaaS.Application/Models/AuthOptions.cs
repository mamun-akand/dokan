namespace ECommerceSaaS.Application.Models;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int MaxFailedAccessAttempts { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 180;

    public string GoogleClientId { get; set; } = string.Empty;

    public bool RevealVerificationCodes { get; set; }

    public int MinimumPasswordLength { get; set; } = 8;

    public TimeSpan LockoutDuration => TimeSpan.FromMinutes(LockoutMinutes);

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(RefreshTokenDays);
}
