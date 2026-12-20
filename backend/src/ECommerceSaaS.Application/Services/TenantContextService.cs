using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class TenantContextService : ITenantContextService
{
    private static readonly IReadOnlySet<string> GuestPermissions = new HashSet<string>(StringComparer.Ordinal)
    {
        PermissionCodes.ItemRead, PermissionCodes.CategoryRead, PermissionCodes.BrandRead, PermissionCodes.UnitRead,
    };

    private readonly IAccountRepository _accounts;
    private readonly IUserRepository _users;
    private readonly IBranchRepository _branches;
    private readonly ILogger<TenantContextService> _logger;

    public TenantContextService(IAccountRepository accounts, IUserRepository users, IBranchRepository branches, ILogger<TenantContextService> logger)
    {
        _accounts = accounts;
        _users = users;
        _branches = branches;
        _logger = logger;
    }

    public async Task<TenantContext> ResolveAsync(TokenClaims claims, int? requestedBranchId, string? correlationId, CancellationToken ct)
    {
        var state = await _users.GetSecurityStateAsync(claims.AccountId, claims.UserId, ct);

        if (state is null || !state.IsActive)
        {
            _logger.LogWarning("Token refused: user {UserId} of account {AccountId} is missing or inactive", claims.UserId, claims.AccountId);
            throw new UnauthorizedException("Session is no longer valid");
        }

        if (state.SecurityStamp != claims.SecurityStamp)
        {
            _logger.LogWarning("Token refused: stale security stamp for user {UserId}", claims.UserId);
            throw new UnauthorizedException("Session is no longer valid");
        }

        var allowed = claims.AllowedBranchIds.Where(id => id > 0).ToHashSet();

        return new TenantContext
        {
            AccountId = claims.AccountId,
            UserId = claims.UserId,
            BranchId = await ResolveBranchAsync(claims, requestedBranchId, allowed, ct),
            UserType = state.UserType,
            HasAllBranches = claims.HasAllBranches,
            AllowedBranchIds = allowed,
            Permissions = claims.Permissions.ToHashSet(StringComparer.Ordinal),
            CorrelationId = correlationId,
        };
    }

    public async Task<TenantContext> ResolveGuestAsync(string shopCode, int? requestedBranchId, string? correlationId, CancellationToken ct)
    {
        var account = await _accounts.GetAuthInfoByCodeAsync(shopCode.Trim(), ct);

        if (account is null || !account.IsActive)
        {
            throw new NotFoundException("Shop");
        }

        var defaultBranchId = await _branches.GetDefaultBranchIdAsync(account.AccountId, ct);
        var branches = await _branches.ListForUserAsync(account.AccountId, null, defaultBranchId, ct);
        var branchIds = branches.Select(b => b.BranchId).ToHashSet();

        if (requestedBranchId is { } requested && !branchIds.Contains(requested))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return new TenantContext
        {
            AccountId = account.AccountId,
            UserId = 0,
            BranchId = requestedBranchId ?? defaultBranchId ?? branchIds.FirstOrDefault(),
            UserType = UserTypes.Customer,
            HasAllBranches = false,
            AllowedBranchIds = branchIds,
            Permissions = GuestPermissions,
            CorrelationId = correlationId,
        };
    }

    private async Task<int> ResolveBranchAsync(TokenClaims claims, int? requestedBranchId, IReadOnlySet<int> allowed, CancellationToken ct)
    {
        if (requestedBranchId is not { } requested)
        {
            return claims.BranchId;
        }

        var permitted = requested > 0
            && (claims.HasAllBranches ? await _branches.ExistsAsync(claims.AccountId, requested, ct) : allowed.Contains(requested));

        if (!permitted)
        {
            _logger.LogWarning("Branch access denied: user {UserId} requested branch {BranchId}", claims.UserId, requested);
            throw new ForbiddenException("You do not have access to this branch");
        }

        return requested;
    }
}
