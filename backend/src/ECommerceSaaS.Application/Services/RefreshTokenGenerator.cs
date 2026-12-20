using System.Security.Cryptography;
using System.Text;

namespace ECommerceSaaS.Application.Services;

internal static class RefreshTokenGenerator
{
    private const int TokenSizeBytes = 32;

    public static (string Token, string TokenHash) Create()
    {
        var raw = RandomNumberGenerator.GetBytes(TokenSizeBytes);
        var token = Base64UrlEncode(raw);
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
