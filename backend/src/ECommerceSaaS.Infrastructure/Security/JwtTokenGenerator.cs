using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceSaaS.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;

    public JwtTokenGenerator(JwtOptions options, TimeProvider clock)
    {
        _options = options;
        _clock = clock;
    }

    public AccessToken Create(AccessTokenRequest request)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, request.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(AppClaimTypes.UserId, request.UserId.ToString()),
            new(AppClaimTypes.AccountId, request.AccountId.ToString()),
            new(AppClaimTypes.BranchId, request.BranchId.ToString()),
            new(AppClaimTypes.UserType, request.UserType.ToString()),
            new(AppClaimTypes.SecurityStamp, request.SecurityStamp.ToString()),
            new(AppClaimTypes.AllBranches, request.HasAllBranches ? "1" : "0"),
        };

        foreach (var branchId in request.AllowedBranchIds)
        {
            claims.Add(new Claim(AppClaimTypes.AllowedBranch, branchId.ToString()));
        }

        foreach (var permission in request.Permissions)
        {
            claims.Add(new Claim(AppClaimTypes.Permission, permission));
        }

        foreach (var roleCode in request.RoleCodes)
        {
            claims.Add(new Claim(AppClaimTypes.RoleCode, roleCode));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(_options.Issuer, _options.Audience, claims, now, expiresAt, credentials);

        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
