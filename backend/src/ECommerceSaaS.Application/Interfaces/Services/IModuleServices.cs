using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;


public interface IAccountService
{
    Task<AccountResponse> GetCurrentAsync(TenantContext tenant, CancellationToken ct);

    Task<AccountResponse> UpdateCurrentAsync(TenantContext tenant, UpdateAccountRequest request, CancellationToken ct);
}

public interface IBranchService
{
    Task<PagedResult<BranchResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);

    Task<BranchResponse> GetAsync(TenantContext tenant, int branchId, CancellationToken ct);

    Task<BranchResponse> CreateAsync(TenantContext tenant, CreateBranchRequest request, CancellationToken ct);

    Task<BranchResponse> UpdateAsync(TenantContext tenant, int branchId, UpdateBranchRequest request, CancellationToken ct);

    Task<BranchResponse> SetLocationAsync(TenantContext tenant, int branchId, SetBranchLocationRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int branchId, CancellationToken ct);
}

public interface IWarehouseService
{
    Task<PagedResult<WarehouseResponse>> SearchAsync(TenantContext tenant, int? branchId, PageQuery query, CancellationToken ct);

    Task<WarehouseResponse> GetAsync(TenantContext tenant, int warehouseId, CancellationToken ct);

    Task<WarehouseResponse> CreateAsync(TenantContext tenant, CreateWarehouseRequest request, CancellationToken ct);

    Task<WarehouseResponse> UpdateAsync(TenantContext tenant, int warehouseId, UpdateWarehouseRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int warehouseId, CancellationToken ct);
}

public interface IUserService
{
    Task<PagedResult<UserResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);

    Task<UserDetailResponse> GetAsync(TenantContext tenant, int userId, CancellationToken ct);

    Task<UserResponse> CreateAsync(TenantContext tenant, CreateUserRequest request, CancellationToken ct);

    Task<UserResponse> UpdateAsync(TenantContext tenant, int userId, UpdateUserRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int userId, CancellationToken ct);

    Task AssignBranchesAsync(TenantContext tenant, int userId, AssignBranchesRequest request, CancellationToken ct);

    Task AssignRolesAsync(TenantContext tenant, int userId, AssignRolesRequest request, CancellationToken ct);
}

public interface IRoleService
{
    Task<PagedResult<RoleResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct);

    Task<RoleDetailResponse> GetAsync(TenantContext tenant, int roleId, CancellationToken ct);

    Task<RoleDetailResponse> CreateAsync(TenantContext tenant, CreateRoleRequest request, CancellationToken ct);

    Task<RoleDetailResponse> UpdateAsync(TenantContext tenant, int roleId, UpdateRoleRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int roleId, CancellationToken ct);

    Task<IReadOnlyList<PermissionResponse>> ListPermissionsAsync(TenantContext tenant, CancellationToken ct);
}
