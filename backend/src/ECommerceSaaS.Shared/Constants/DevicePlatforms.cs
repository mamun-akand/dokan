namespace ECommerceSaaS.Shared.Constants;

public static class DevicePlatforms
{
    public const string Android = "android";
    public const string Ios = "ios";
    public const string Web = "web";

    /// <summary>
    /// An Android build (1.3.2 on) that rings a new order itself, like a call: the push arrives as data
    /// only and the phone wakes its screen and keeps ringing until someone answers. Older builds register
    /// as plain "android" and keep the ordinary notification, so they are never left silent.
    /// </summary>
    public const string AndroidRing = "android-ring";

    public static bool IsValid(string? platform) => platform is Android or Ios or Web or AndroidRing;
}
