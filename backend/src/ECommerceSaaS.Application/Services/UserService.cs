using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class UserService : IUserService
{
    private static readonly HashSet<string> Sortable = new(StringComparer.OrdinalIgnoreCase) { "fullName", "userName", "email" };

    private readonly IUserRepository _users;
    private readonly IBranchRepository _branches;
    private readonly IRoleRepository _roles;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository users, IBranchRepository branches, IRoleRepository roles, IPasswordHasher passwordHasher, ILogger<UserService> logger)
    {
        _users = users;
        _branches = branches;
        _roles = roles;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public Task<PagedResult<UserResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct)
    {
        return _users.SearchAsync(tenant.AccountId, Normalise(query), ct);
    }

    public async Task<UserDetailResponse> GetAsync(TenantContext tenant, int userId, CancellationToken ct)
    {
        var user = await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");
        var grants = await _users.GetBranchGrantsAsync(tenant.AccountId, userId, ct);
        var roleIds = await _users.GetRoleIdsAsync(tenant.AccountId, userId, ct);
        var roleCodes = await _users.GetRoleCodesAsync(tenant.AccountId, userId, ct);

        return new UserDetailResponse
        {
            User = user,
            RoleIds = roleIds,
            RoleCodes = roleCodes,
            BranchIds = grants.Select(g => g.BranchId).ToList(),
            HasAllBranches = grants.Any(g => g.BranchId == 0),
            DefaultBranchId = grants.FirstOrDefault(g => g.IsDefault && g.BranchId > 0)?.BranchId,
        };
    }

    public async Task<UserResponse> CreateAsync(TenantContext tenant, CreateUserRequest request, CancellationToken ct)
    {
        var userName = request.UserName.Trim();
        var email = Clean(request.Email)?.ToLowerInvariant();
        var phone = Clean(request.Phone);

        if (await _users.UserNameExistsAsync(tenant.AccountId, userName, null, ct))
        {
            throw new ConflictException($"User name '{userName}' is already used in this account");
        }

        await EnsureContactsFreeAsync(tenant, email, phone, null, ct);

        await EnsureHomeBranchAllowedAsync(tenant, request.HomeBranchId, ct);

        var write = new UserWrite
        {
            UserName = userName,
            Email = email,
            Phone = phone,
            FullName = request.FullName.Trim(),
            HomeBranchId = request.HomeBranchId,
            UserType = UserTypes.Staff,
        };

        var userId = await _users.CreateAsync(tenant.AccountId, new NewUser(write, _passwordHasher.Hash(request.Password)), tenant.UserId, ct);

        var grant = request.HomeBranchId > 0 ? new BranchGrant(request.HomeBranchId, true) : new BranchGrant(0, false);
        await _users.ReplaceBranchGrantsAsync(tenant.AccountId, userId, [grant], tenant.UserId, ct);

        _logger.LogInformation("User {NewUserId} created in account {AccountId} by user {UserId}", userId, tenant.AccountId, tenant.UserId);

        return await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");
    }

    public async Task<UserResponse> UpdateAsync(TenantContext tenant, int userId, UpdateUserRequest request, CancellationToken ct)
    {
        var existing = await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");

        if (userId == tenant.UserId && !request.IsActive)
        {
            throw new ConflictException("You cannot deactivate your own account");
        }

        var userName = request.UserName.Trim();
        var email = Clean(request.Email)?.ToLowerInvariant();
        var phone = Clean(request.Phone);

        if (await _users.UserNameExistsAsync(tenant.AccountId, userName, userId, ct))
        {
            throw new ConflictException($"User name '{userName}' is already used in this account");
        }

        await EnsureContactsFreeAsync(tenant, email, phone, userId, ct);

        await EnsureHomeBranchAllowedAsync(tenant, request.HomeBranchId, ct);

        var write = new UserWrite
        {
            UserName = userName,
            Email = email,
            Phone = phone,
            FullName = request.FullName.Trim(),
            HomeBranchId = request.HomeBranchId,
            UserType = existing.UserType == "Customer" ? UserTypes.Customer : UserTypes.Staff,
            IsActive = request.IsActive,
        };

        if (!await _users.UpdateAsync(tenant.AccountId, userId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("User");
        }

        return await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");
    }

    public async Task DeleteAsync(TenantContext tenant, int userId, CancellationToken ct)
    {
        if (userId == tenant.UserId)
        {
            throw new ConflictException("You cannot delete your own account");
        }

        if (!await _users.SoftDeleteAsync(tenant.AccountId, userId, tenant.UserId, ct))
        {
            throw new NotFoundException("User");
        }

        _logger.LogInformation("User {TargetUserId} deleted from account {AccountId} by user {UserId}", userId, tenant.AccountId, tenant.UserId);
    }

    public async Task AssignBranchesAsync(TenantContext tenant, int userId, AssignBranchesRequest request, CancellationToken ct)
    {
        _ = await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");

        var grants = request.AllBranches
            ? BuildAllBranchGrant(tenant)
            : await BuildBranchGrantsAsync(tenant, request, ct);

        await _users.ReplaceBranchGrantsAsync(tenant.AccountId, userId, grants, tenant.UserId, ct);

        _logger.LogInformation("Branch grants replaced for user {TargetUserId} by user {UserId}", userId, tenant.UserId);
    }

    public async Task AssignRolesAsync(TenantContext tenant, int userId, AssignRolesRequest request, CancellationToken ct)
    {
        _ = await _users.GetAsync(tenant.AccountId, userId, ct) ?? throw new NotFoundException("User");

        var roleIds = request.RoleIds.Where(id => id > 0).Distinct().ToList();
        var existing = await _roles.FilterExistingAsync(tenant.AccountId, roleIds, ct);

        var unknown = roleIds.Except(existing).ToList();

        if (unknown.Count > 0)
        {
            throw new ValidationException("roleIds", $"Unknown role(s): {string.Join(", ", unknown)}");
        }

        await EnsureCallerHoldsPermissionsAsync(tenant, roleIds, ct);
        await _users.ReplaceRolesAsync(tenant.AccountId, userId, roleIds, tenant.UserId, ct);

        _logger.LogInformation("Roles replaced for user {TargetUserId} by user {UserId}: {RoleIds}", userId, tenant.UserId, roleIds);
    }

    private static List<BranchGrant> BuildAllBranchGrant(TenantContext tenant)
    {
        if (!tenant.HasAllBranches)
        {
            throw new ForbiddenException("You cannot grant access to branches you do not hold");
        }

        return [new BranchGrant(0, false)];
    }

    private async Task<List<BranchGrant>> BuildBranchGrantsAsync(TenantContext tenant, AssignBranchesRequest request, CancellationToken ct)
    {
        var branchIds = request.BranchIds.Where(id => id > 0).Distinct().ToList();

        if (branchIds.Count == 0)
        {
            throw new ValidationException("branchIds", "Select at least one branch");
        }

        foreach (var branchId in branchIds)
        {
            if (!tenant.CanAccessBranch(branchId))
            {
                throw new ForbiddenException("You cannot grant access to branches you do not hold");
            }

            if (!await _branches.ExistsAsync(tenant.AccountId, branchId, ct))
            {
                throw new NotFoundException("Branch");
            }
        }

        if (request.DefaultBranchId is { } preferred && !branchIds.Contains(preferred))
        {
            throw new ValidationException("defaultBranchId", "The default branch must be one of the granted branches");
        }

        var defaultBranchId = request.DefaultBranchId ?? branchIds[0];

        return branchIds.Select(id => new BranchGrant(id, id == defaultBranchId)).ToList();
    }

    private async Task EnsureCallerHoldsPermissionsAsync(TenantContext tenant, IReadOnlyList<int> roleIds, CancellationToken ct)
    {
        if (roleIds.Count == 0)
        {
            return;
        }

        var granted = await _roles.GetPermissionCodesForRolesAsync(tenant.AccountId, roleIds, ct);
        var missing = granted.Where(code => !tenant.HasPermission(code)).ToList();

        if (missing.Count > 0)
        {
            _logger.LogWarning("User {UserId} tried to grant permissions they do not hold: {Missing}", tenant.UserId, missing);
            throw new ForbiddenException("You cannot grant permissions you do not hold yourself");
        }
    }

    private async Task EnsureHomeBranchAllowedAsync(TenantContext tenant, int homeBranchId, CancellationToken ct)
    {
        if (homeBranchId == 0)
        {
            if (!tenant.HasAllBranches)
            {
                throw new ForbiddenException("You cannot create an all-branch user");
            }

            return;
        }

        if (!tenant.CanAccessBranch(homeBranchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        if (!await _branches.ExistsAsync(tenant.AccountId, homeBranchId, ct))
        {
            throw new NotFoundException("Branch");
        }
    }

    private static PageQuery Normalise(PageQuery query) => new()
    {
        PageNumber = query.SafePageNumber,
        PageSize = query.SafePageSize,
        Search = query.Search?.Trim(),
        SortBy = query.ResolveSort(Sortable, "fullName"),
        SortDirection = query.IsDescending ? "desc" : "asc",
    };

    private async Task EnsureContactsFreeAsync(TenantContext tenant, string? email, string? phone, int? excludeUserId, CancellationToken ct)
    {
        if (email is not null && await _users.EmailExistsAsync(tenant.AccountId, email, excludeUserId, ct))
        {
            throw new ConflictException($"Email '{email}' is already used in this account");
        }

        if (phone is not null && await _users.PhoneExistsAsync(tenant.AccountId, phone, excludeUserId, ct))
        {
            throw new ConflictException($"Phone '{phone}' is already used in this account");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
