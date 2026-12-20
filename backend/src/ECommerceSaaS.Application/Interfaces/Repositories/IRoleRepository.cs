using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IRoleRepository
{
    Task<PagedResult<RoleResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct);

    Task<RoleResponse?> GetAsync(int accountId, int roleId, CancellationToken ct);

    Task<RoleResponse?> GetByCodeAsync(int accountId, string roleCode, CancellationToken ct);

    Task<IReadOnlyList<string>> GetPermissionCodesAsync(int accountId, int roleId, CancellationToken ct);

    Task<IReadOnlyList<string>> GetPermissionCodesForRolesAsync(int accountId, IReadOnlyList<int> roleIds, CancellationToken ct);

    Task<IReadOnlyList<int>> FilterExistingAsync(int accountId, IReadOnlyList<int> roleIds, CancellationToken ct);

    Task<bool> CodeExistsAsync(int accountId, string roleCode, int? excludeRoleId, CancellationToken ct);

    Task<int> CountUsersAsync(int accountId, int roleId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, RoleWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int roleId, RoleWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int roleId, int actingUserId, CancellationToken ct);

    Task ReplacePermissionsAsync(int accountId, int roleId, IReadOnlyList<int> permissionIds, int actingUserId, CancellationToken ct);
}
