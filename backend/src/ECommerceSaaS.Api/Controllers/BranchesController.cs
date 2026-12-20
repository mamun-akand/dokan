using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/branches")]
public sealed class BranchesController : ApiControllerBase
{
    private readonly IBranchService _branches;

    public BranchesController(IBranchService branches) => _branches = branches;

    [HttpGet]
    [RequirePermission(PermissionCodes.BranchRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct)
    {
        return Ok(Success(await _branches.SearchAsync(Tenant, query, ct)));
    }

    [HttpGet("{branchId:int}")]
    [RequirePermission(PermissionCodes.BranchRead)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Get(int branchId, CancellationToken ct)
    {
        return Ok(Success(await _branches.GetAsync(Tenant, branchId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.BranchCreate)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Create(CreateBranchRequest request, CancellationToken ct)
    {
        var branch = await _branches.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { branchId = branch.BranchId }, Success(branch, "Branch created"));
    }

    [HttpPut("{branchId:int}")]
    [RequirePermission(PermissionCodes.BranchUpdate)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Update(int branchId, UpdateBranchRequest request, CancellationToken ct)
    {
        return Ok(Success(await _branches.UpdateAsync(Tenant, branchId, request, ct), "Branch updated"));
    }

    [HttpPut("{branchId:int}/location")]
    [RequirePermission(PermissionCodes.BranchUpdate)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> SetLocation(int branchId, SetBranchLocationRequest request, CancellationToken ct)
    {
        return Ok(Success(await _branches.SetLocationAsync(Tenant, branchId, request, ct), "Location saved"));
    }

    [HttpDelete("{branchId:int}")]
    [RequirePermission(PermissionCodes.BranchDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int branchId, CancellationToken ct)
    {
        await _branches.DeleteAsync(Tenant, branchId, ct);

        return Ok(Success("Branch deleted"));
    }
}
