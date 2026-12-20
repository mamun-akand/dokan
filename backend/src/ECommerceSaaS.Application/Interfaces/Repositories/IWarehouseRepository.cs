using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IWarehouseRepository
{
    Task<PagedResult<WarehouseResponse>> SearchAsync(int accountId, IReadOnlySet<int>? allowedBranchIds, int? branchId, PageQuery query, CancellationToken ct);

    Task<WarehouseResponse?> GetAsync(int accountId, int warehouseId, CancellationToken ct);

    Task<bool> ExistsInBranchAsync(int accountId, int branchId, int warehouseId, CancellationToken ct);

    Task<bool> CodeExistsAsync(int accountId, string warehouseCode, int? excludeWarehouseId, CancellationToken ct);

    Task<int> CountByBranchAsync(int accountId, int branchId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, WarehouseWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int warehouseId, WarehouseWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int warehouseId, int actingUserId, CancellationToken ct);

    Task ClearDefaultAsync(int accountId, int branchId, int keepWarehouseId, int actingUserId, CancellationToken ct);
}
