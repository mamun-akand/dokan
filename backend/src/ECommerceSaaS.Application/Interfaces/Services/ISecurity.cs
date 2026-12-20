using ECommerceSaaS.Application.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerification Verify(string passwordHash, string providedPassword);
}

public interface IJwtTokenGenerator
{
    AccessToken Create(AccessTokenRequest request);
}

public interface IVerificationSender
{
    Task<bool> SendAsync(string channel, string target, string code, CancellationToken ct);
}

public sealed record GoogleIdentity(string Email, bool EmailVerified, string? Name);

public interface IGoogleTokenVerifier
{
    bool IsConfigured { get; }

    Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken ct);
}

public interface ITranslationService
{
    Task<string?> SuggestAsync(string text, string to, CancellationToken ct);
}

public interface IPublicTranslator
{
    Task<string?> TranslateAsync(string text, string from, string to, CancellationToken ct);
}

public sealed record PushMessage(string Title, string Body, IReadOnlyDictionary<string, string> Data, string Link, string Sound = "default")
{
    /// <summary>Ring like a call: sent as data only, the phone (an "android-ring" build) raises the alarm itself.</summary>
    public bool Ring { get; init; }
}

public interface IPushSender
{
    bool IsConfigured { get; }

    Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct);
}
