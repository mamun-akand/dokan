namespace ECommerceSaaS.Shared.Constants;

public static class PushSounds
{
    public const string System = "default";
    public const string Off = "off";
    public const string Default = "chime";

    public static readonly IReadOnlyList<string> Choices = ["alarm", "chime", "doorbell", "register", "voice_en", "voice_bn"];

    public static bool IsValid(string? name) => name == Off || Choices.Contains(name ?? string.Empty);
}
