namespace ECommerceSaaS.Shared.Constants;

public static class UserTypes
{
    public const byte Staff = 1;

    public const byte Customer = 2;

    public static string ToName(byte userType) => userType switch
    {
        Staff => "Staff",
        Customer => "Customer",
        _ => "Unknown",
    };
}

public static class VerificationChannels
{
    public const byte Email = 1;
    public const byte Phone = 2;
}

public static class PriceChangeSource
{
    public const string Manual = "manual";
    public const string Import = "import";
}
