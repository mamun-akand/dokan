namespace ECommerceSaaS.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ECommerceSaaS";

    public string Audience { get; set; } = "ECommerceSaaS.Client";

    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
}
