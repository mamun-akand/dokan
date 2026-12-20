using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using Microsoft.AspNetCore.Identity;

namespace ECommerceSaaS.Infrastructure.Security;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Subject = new();

    public string Hash(string password) => Hasher.HashPassword(Subject, password);

    public PasswordVerification Verify(string passwordHash, string providedPassword)
    {
        try
        {
            return Hasher.VerifyHashedPassword(Subject, passwordHash, providedPassword) switch
            {
                PasswordVerificationResult.Success => PasswordVerification.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.SuccessRehashNeeded,
                _ => PasswordVerification.Failed,
            };
        }
        catch (FormatException)
        {
            return PasswordVerification.Failed;
        }
    }
}
