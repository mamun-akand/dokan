using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class WarehouseService : IWarehouseService
{
    private static readonly HashSet<string> Sortable = new(StringComparer.OrdinalIgnoreCase) { "name", "warehouseCode", "city" };

    private readonly IWarehouseRepository _warehouses;
    private readonly IBranchRepository _branches;
    private readonly ILogger<WarehouseService> _logger;

    public WarehouseService(IWarehouseRepository warehouses, IBranchRepository branches, ILogger<WarehouseService> logger)
    {
        _warehouses = warehouses;
        _branches = branches;
        _logger = logger;
    }

    public Task<PagedResult<WarehouseResponse>> SearchAsync(TenantContext tenant, int? branchId, PageQuery query, CancellationToken ct)
    {
        if (branchId is { } requested && !tenant.CanAccessBranch(requested))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return _warehouses.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, branchId, Normalise(query), ct);
    }

    public async Task<WarehouseResponse> GetAsync(TenantContext tenant, int warehouseId, CancellationToken ct)
    {
        var warehouse = await _warehouses.GetAsync(tenant.AccountId, warehouseId, ct) ?? throw new NotFoundException("Warehouse");

        if (!tenant.CanAccessBranch(warehouse.BranchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return warehouse;
    }

    public async Task<WarehouseResponse> CreateAsync(TenantContext tenant, CreateWarehouseRequest request, CancellationToken ct)
    {
        await EnsureBranchUsableAsync(tenant, request.BranchId, ct);

        var code = request.WarehouseCode.Trim();

        if (await _warehouses.CodeExistsAsync(tenant.AccountId, code, null, ct))
        {
            throw new ConflictException($"Warehouse code '{code}' is already used in this account");
        }

        var write = new WarehouseWrite
        {
            BranchId = request.BranchId,
            WarehouseCode = code,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            AddressLine1 = Clean(request.AddressLine1),
            AddressLine2 = Clean(request.AddressLine2),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            CountryCode = Clean(request.CountryCode)?.ToUpperInvariant(),
            IsDefault = request.IsDefault,
        };

        var warehouseId = await _warehouses.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);

        if (request.IsDefault)
        {
            await _warehouses.ClearDefaultAsync(tenant.AccountId, request.BranchId, warehouseId, tenant.UserId, ct);
        }

        _logger.LogInformation("Warehouse {WarehouseId} created in branch {BranchId} by user {UserId}", warehouseId, request.BranchId, tenant.UserId);

        return await _warehouses.GetAsync(tenant.AccountId, warehouseId, ct) ?? throw new NotFoundException("Warehouse");
    }

    public async Task<WarehouseResponse> UpdateAsync(TenantContext tenant, int warehouseId, UpdateWarehouseRequest request, CancellationToken ct)
    {
        var existing = await GetAsync(tenant, warehouseId, ct);
        var code = request.WarehouseCode.Trim();

        if (await _warehouses.CodeExistsAsync(tenant.AccountId, code, warehouseId, ct))
        {
            throw new ConflictException($"Warehouse code '{code}' is already used in this account");
        }

        var write = new WarehouseWrite
        {
            BranchId = existing.BranchId,
            WarehouseCode = code,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            AddressLine1 = Clean(request.AddressLine1),
            AddressLine2 = Clean(request.AddressLine2),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            CountryCode = Clean(request.CountryCode)?.ToUpperInvariant(),
            IsDefault = request.IsDefault,
            IsActive = request.IsActive,
        };

        if (!await _warehouses.UpdateAsync(tenant.AccountId, warehouseId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Warehouse");
        }

        if (request.IsDefault)
        {
            await _warehouses.ClearDefaultAsync(tenant.AccountId, existing.BranchId, warehouseId, tenant.UserId, ct);
        }

        return await _warehouses.GetAsync(tenant.AccountId, warehouseId, ct) ?? throw new NotFoundException("Warehouse");
    }

    public async Task DeleteAsync(TenantContext tenant, int warehouseId, CancellationToken ct)
    {
        await GetAsync(tenant, warehouseId, ct);

        if (!await _warehouses.SoftDeleteAsync(tenant.AccountId, warehouseId, tenant.UserId, ct))
        {
            throw new NotFoundException("Warehouse");
        }

        _logger.LogInformation("Warehouse {WarehouseId} deleted from account {AccountId} by user {UserId}", warehouseId, tenant.AccountId, tenant.UserId);
    }

    private async Task EnsureBranchUsableAsync(TenantContext tenant, int branchId, CancellationToken ct)
    {
        if (branchId <= 0)
        {
            throw new ValidationException("branchId", "A warehouse must belong to a real branch");
        }

        if (!tenant.CanAccessBranch(branchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        if (!await _branches.ExistsAsync(tenant.AccountId, branchId, ct))
        {
            throw new NotFoundException("Branch");
        }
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
