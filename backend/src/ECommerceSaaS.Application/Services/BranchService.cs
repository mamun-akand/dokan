using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class BranchService : IBranchService
{
    private static readonly HashSet<string> Sortable = new(StringComparer.OrdinalIgnoreCase) { "name", "branchCode", "city" };

    private readonly IBranchRepository _branches;
    private readonly IWarehouseRepository _warehouses;
    private readonly ILogger<BranchService> _logger;

    public BranchService(IBranchRepository branches, IWarehouseRepository warehouses, ILogger<BranchService> logger)
    {
        _branches = branches;
        _warehouses = warehouses;
        _logger = logger;
    }

    public Task<PagedResult<BranchResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct)
    {
        return _branches.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, Normalise(query), ct);
    }

    public async Task<BranchResponse> GetAsync(TenantContext tenant, int branchId, CancellationToken ct)
    {
        var branch = await _branches.GetAsync(tenant.AccountId, branchId, ct) ?? throw new NotFoundException("Branch");

        if (!tenant.CanAccessBranch(branchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return branch;
    }

    public async Task<BranchResponse> CreateAsync(TenantContext tenant, CreateBranchRequest request, CancellationToken ct)
    {
        var code = request.BranchCode.Trim();

        if (await _branches.CodeExistsAsync(tenant.AccountId, code, null, ct))
        {
            throw new ConflictException($"Branch code '{code}' is already used in this account");
        }

        var write = new BranchWrite
        {
            BranchCode = code,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            AddressLine1 = Clean(request.AddressLine1),
            AddressLine2 = Clean(request.AddressLine2),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            CountryCode = Clean(request.CountryCode)?.ToUpperInvariant(),
            IsDefault = request.IsDefault,
        };

        var branchId = await _branches.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);

        if (request.IsDefault)
        {
            await _branches.ClearDefaultAsync(tenant.AccountId, branchId, tenant.UserId, ct);
        }

        _logger.LogInformation("Branch {BranchId} created in account {AccountId} by user {UserId}", branchId, tenant.AccountId, tenant.UserId);

        return await _branches.GetAsync(tenant.AccountId, branchId, ct) ?? throw new NotFoundException("Branch");
    }

    public async Task<BranchResponse> SetLocationAsync(TenantContext tenant, int branchId, SetBranchLocationRequest request, CancellationToken ct)
    {
        // Six decimals is about 10cm - more than the map can show.
        var latitude = request.Latitude is null ? (decimal?)null : Math.Round(request.Latitude.Value, 6);
        var longitude = request.Longitude is null ? (decimal?)null : Math.Round(request.Longitude.Value, 6);

        if (!await _branches.SetLocationAsync(tenant.AccountId, branchId, latitude, longitude, tenant.UserId, ct))
        {
            throw new NotFoundException("Branch");
        }

        return await _branches.GetAsync(tenant.AccountId, branchId, ct) ?? throw new NotFoundException("Branch");
    }

    public async Task<BranchResponse> UpdateAsync(TenantContext tenant, int branchId, UpdateBranchRequest request, CancellationToken ct)
    {
        await GetAsync(tenant, branchId, ct);

        var code = request.BranchCode.Trim();

        if (await _branches.CodeExistsAsync(tenant.AccountId, code, branchId, ct))
        {
            throw new ConflictException($"Branch code '{code}' is already used in this account");
        }

        var write = new BranchWrite
        {
            BranchCode = code,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            AddressLine1 = Clean(request.AddressLine1),
            AddressLine2 = Clean(request.AddressLine2),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            CountryCode = Clean(request.CountryCode)?.ToUpperInvariant(),
            IsDefault = request.IsDefault,
            IsActive = request.IsActive,
        };

        if (!await _branches.UpdateAsync(tenant.AccountId, branchId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Branch");
        }

        if (request.IsDefault)
        {
            await _branches.ClearDefaultAsync(tenant.AccountId, branchId, tenant.UserId, ct);
        }

        return await _branches.GetAsync(tenant.AccountId, branchId, ct) ?? throw new NotFoundException("Branch");
    }

    public async Task DeleteAsync(TenantContext tenant, int branchId, CancellationToken ct)
    {
        await GetAsync(tenant, branchId, ct);

        var warehouses = await _warehouses.CountByBranchAsync(tenant.AccountId, branchId, ct);

        if (warehouses > 0)
        {
            throw new ConflictException($"This branch still has {warehouses} warehouse(s). Delete or move them first.");
        }

        if (await _branches.CountActiveAsync(tenant.AccountId, ct) <= 1)
        {
            throw new ConflictException("An account must keep at least one branch");
        }

        if (!await _branches.SoftDeleteAsync(tenant.AccountId, branchId, tenant.UserId, ct))
        {
            throw new NotFoundException("Branch");
        }

        _logger.LogInformation("Branch {BranchId} deleted from account {AccountId} by user {UserId}", branchId, tenant.AccountId, tenant.UserId);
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
