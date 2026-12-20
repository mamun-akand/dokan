namespace ECommerceSaaS.Application.Models;

public sealed class PayloadEncryptionOptions
{
    public const string SectionName = "PayloadEncryption";

    // Shared passphrase (32+ characters). Empty means sealed requests are refused and replies go out plain.
    public string Key { get; set; } = string.Empty;

    // Once every shipped client seals its traffic, flip this so a plain /api call is refused.
    public bool Required { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Key);
}
