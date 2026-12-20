using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/users")]
public sealed class UsersController : ApiControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users) => _users = users;

    [HttpGet]
    [RequirePermission(PermissionCodes.UserRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct)
    {
        return Ok(Success(await _users.SearchAsync(Tenant, query, ct)));
    }

    [HttpGet("{userId:int}")]
    [RequirePermission(PermissionCodes.UserRead)]
    public async Task<ActionResult<ApiResponse<UserDetailResponse>>> Get(int userId, CancellationToken ct)
    {
        return Ok(Success(await _users.GetAsync(Tenant, userId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.UserCreate)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await _users.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { userId = user.UserId }, Success(user, "User created"));
    }

    [HttpPut("{userId:int}")]
    [RequirePermission(PermissionCodes.UserUpdate)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Update(int userId, UpdateUserRequest request, CancellationToken ct)
    {
        return Ok(Success(await _users.UpdateAsync(Tenant, userId, request, ct), "User updated"));
    }

    [HttpDelete("{userId:int}")]
    [RequirePermission(PermissionCodes.UserDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int userId, CancellationToken ct)
    {
        await _users.DeleteAsync(Tenant, userId, ct);

        return Ok(Success("User deleted"));
    }

    [HttpPut("{userId:int}/branches")]
    [RequirePermission(PermissionCodes.UserAssignBranch)]
    public async Task<ActionResult<ApiResponse<string>>> AssignBranches(int userId, AssignBranchesRequest request, CancellationToken ct)
    {
        await _users.AssignBranchesAsync(Tenant, userId, request, ct);

        return Ok(Success("Branch access updated"));
    }

    [HttpPut("{userId:int}/roles")]
    [RequirePermission(PermissionCodes.UserAssignRole)]
    public async Task<ActionResult<ApiResponse<string>>> AssignRoles(int userId, AssignRolesRequest request, CancellationToken ct)
    {
        await _users.AssignRolesAsync(Tenant, userId, request, ct);

        return Ok(Success("Roles updated"));
    }
}
