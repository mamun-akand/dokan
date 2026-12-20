using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class RoleService : IRoleService
{
    private static readonly HashSet<string> Sortable = new(StringComparer.OrdinalIgnoreCase) { "name", "roleCode" };

    private readonly IRoleRepository _roles;
    private readonly IPermissionRepository _permissions;
    private readonly ILogger<RoleService> _logger;

    public RoleService(IRoleRepository roles, IPermissionRepository permissions, ILogger<RoleService> logger)
    {
        _roles = roles;
        _permissions = permissions;
        _logger = logger;
    }

    public Task<PagedResult<RoleResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct)
    {
        return _roles.SearchAsync(tenant.AccountId, Normalise(query), ct);
    }

    public async Task<RoleDetailResponse> GetAsync(TenantContext tenant, int roleId, CancellationToken ct)
    {
        var role = await _roles.GetAsync(tenant.AccountId, roleId, ct) ?? throw new NotFoundException("Role");
        var codes = await _roles.GetPermissionCodesAsync(tenant.AccountId, roleId, ct);

        return new RoleDetailResponse { Role = role, PermissionCodes = codes };
    }

    public async Task<RoleDetailResponse> CreateAsync(TenantContext tenant, CreateRoleRequest request, CancellationToken ct)
    {
        var code = request.RoleCode.Trim();

        if (await _roles.CodeExistsAsync(tenant.AccountId, code, null, ct))
        {
            throw new ConflictException($"Role code '{code}' is already used in this account");
        }

        var permissionIds = await ResolvePermissionsAsync(tenant, request.PermissionCodes, ct);

        var write = new RoleWrite
        {
            RoleCode = code,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Description = Clean(request.Description),
        };

        var roleId = await _roles.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);
        await _roles.ReplacePermissionsAsync(tenant.AccountId, roleId, permissionIds, tenant.UserId, ct);

        _logger.LogInformation("Role {RoleId} created in account {AccountId} with {Count} permissions", roleId, tenant.AccountId, permissionIds.Count);

        return await GetAsync(tenant, roleId, ct);
    }

    public async Task<RoleDetailResponse> UpdateAsync(TenantContext tenant, int roleId, UpdateRoleRequest request, CancellationToken ct)
    {
        var existing = await _roles.GetAsync(tenant.AccountId, roleId, ct) ?? throw new NotFoundException("Role");
        var name = request.Name.Trim();

        if (existing.IsSystemRole && !string.Equals(existing.Name, name, StringComparison.Ordinal))
        {
            throw new ConflictException("A system role cannot be renamed");
        }

        var permissionIds = await ResolvePermissionsAsync(tenant, request.PermissionCodes, ct);

        var write = new RoleWrite
        {
            RoleCode = existing.RoleCode,
            Name = name,
            NameBn = Clean(request.NameBn),
            Description = Clean(request.Description),
            IsActive = request.IsActive,
        };

        if (!await _roles.UpdateAsync(tenant.AccountId, roleId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Role");
        }

        await _roles.ReplacePermissionsAsync(tenant.AccountId, roleId, permissionIds, tenant.UserId, ct);

        _logger.LogInformation("Role {RoleId} of account {AccountId} updated by user {UserId}", roleId, tenant.AccountId, tenant.UserId);

        return await GetAsync(tenant, roleId, ct);
    }

    public async Task DeleteAsync(TenantContext tenant, int roleId, CancellationToken ct)
    {
        var existing = await _roles.GetAsync(tenant.AccountId, roleId, ct) ?? throw new NotFoundException("Role");

        if (existing.IsSystemRole)
        {
            throw new ConflictException("A system role cannot be deleted");
        }

        var users = await _roles.CountUsersAsync(tenant.AccountId, roleId, ct);

        if (users > 0)
        {
            throw new ConflictException($"This role is still assigned to {users} user(s)");
        }

        if (!await _roles.SoftDeleteAsync(tenant.AccountId, roleId, tenant.UserId, ct))
        {
            throw new NotFoundException("Role");
        }

        _logger.LogInformation("Role {RoleId} deleted from account {AccountId} by user {UserId}", roleId, tenant.AccountId, tenant.UserId);
    }

    public Task<IReadOnlyList<PermissionResponse>> ListPermissionsAsync(TenantContext tenant, CancellationToken ct)
    {
        return _permissions.ListAsync(ct);
    }

    private async Task<IReadOnlyList<int>> ResolvePermissionsAsync(TenantContext tenant, IReadOnlyList<string> codes, CancellationToken ct)
    {
        var wanted = codes.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct(StringComparer.Ordinal).ToList();

        if (wanted.Count == 0)
        {
            return [];
        }

        var resolved = await _permissions.ResolveIdsAsync(wanted, ct);
        var unknown = wanted.Where(c => !resolved.ContainsKey(c)).ToList();

        if (unknown.Count > 0)
        {
            throw new ValidationException("permissionCodes", $"Unknown permission(s): {string.Join(", ", unknown)}");
        }

        var notHeld = wanted.Where(c => !tenant.HasPermission(c)).ToList();

        if (notHeld.Count > 0)
        {
            _logger.LogWarning("User {UserId} tried to grant permissions they do not hold: {Missing}", tenant.UserId, notHeld);
            throw new ForbiddenException("You cannot grant permissions you do not hold yourself");
        }

        return wanted.Select(c => resolved[c]).ToList();
    }

    private static PageQuery Normalise(PageQuery query) => new()
    {
        PageNumber = query.SafePageNumber,
        PageSize = query.SafePageSize,
        Search = query.Search?.Trim(),
        SortBy = query.ResolveSort(Sortable, "name"),
        SortDirection = query.IsDescending ? "desc" : "asc",
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
