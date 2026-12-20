using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/warehouses")]
public sealed class WarehousesController : ApiControllerBase
{
    private readonly IWarehouseService _warehouses;

    public WarehousesController(IWarehouseService warehouses) => _warehouses = warehouses;

    [HttpGet]
    [RequirePermission(PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<WarehouseResponse>>>> Search([FromQuery] int? branchId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        return Ok(Success(await _warehouses.SearchAsync(Tenant, branchId, query, ct)));
    }

    [HttpGet("{warehouseId:int}")]
    [RequirePermission(PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<WarehouseResponse>>> Get(int warehouseId, CancellationToken ct)
    {
        return Ok(Success(await _warehouses.GetAsync(Tenant, warehouseId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.WarehouseCreate)]
    public async Task<ActionResult<ApiResponse<WarehouseResponse>>> Create(CreateWarehouseRequest request, CancellationToken ct)
    {
        var warehouse = await _warehouses.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { warehouseId = warehouse.WarehouseId }, Success(warehouse, "Warehouse created"));
    }

    [HttpPut("{warehouseId:int}")]
    [RequirePermission(PermissionCodes.WarehouseUpdate)]
    public async Task<ActionResult<ApiResponse<WarehouseResponse>>> Update(int warehouseId, UpdateWarehouseRequest request, CancellationToken ct)
    {
        return Ok(Success(await _warehouses.UpdateAsync(Tenant, warehouseId, request, ct), "Warehouse updated"));
    }

    [HttpDelete("{warehouseId:int}")]
    [RequirePermission(PermissionCodes.WarehouseDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int warehouseId, CancellationToken ct)
    {
        await _warehouses.DeleteAsync(Tenant, warehouseId, ct);

        return Ok(Success("Warehouse deleted"));
    }
}
