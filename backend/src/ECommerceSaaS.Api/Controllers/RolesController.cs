using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Roles;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/roles")]
public sealed class RolesController : ApiControllerBase
{
    private readonly IRoleService _roles;

    public RolesController(IRoleService roles) => _roles = roles;

    [HttpGet]
    [RequirePermission(PermissionCodes.RoleRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct)
    {
        return Ok(Success(await _roles.SearchAsync(Tenant, query, ct)));
    }

    [HttpGet("{roleId:int}")]
    [RequirePermission(PermissionCodes.RoleRead)]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> Get(int roleId, CancellationToken ct)
    {
        return Ok(Success(await _roles.GetAsync(Tenant, roleId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.RoleCreate)]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> Create(CreateRoleRequest request, CancellationToken ct)
    {
        var role = await _roles.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { roleId = role.Role.RoleId }, Success(role, "Role created"));
    }

    [HttpPut("{roleId:int}")]
    [RequirePermission(PermissionCodes.RoleUpdate)]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> Update(int roleId, UpdateRoleRequest request, CancellationToken ct)
    {
        return Ok(Success(await _roles.UpdateAsync(Tenant, roleId, request, ct), "Role updated"));
    }

    [HttpDelete("{roleId:int}")]
    [RequirePermission(PermissionCodes.RoleDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int roleId, CancellationToken ct)
    {
        await _roles.DeleteAsync(Tenant, roleId, ct);

        return Ok(Success("Role deleted"));
    }
}

[Route("api/permissions")]
public sealed class PermissionsController : ApiControllerBase
{
    private readonly IRoleService _roles;

    public PermissionsController(IRoleService roles) => _roles = roles;

    [HttpGet]
    [RequirePermission(PermissionCodes.RoleRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionResponse>>>> List(CancellationToken ct)
    {
        return Ok(Success(await _roles.ListPermissionsAsync(Tenant, ct)));
    }
}
