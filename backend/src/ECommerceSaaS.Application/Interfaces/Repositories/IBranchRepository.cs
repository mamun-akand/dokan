using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IBranchRepository
{
    Task<PagedResult<BranchResponse>> SearchAsync(int accountId, IReadOnlySet<int>? allowedBranchIds, PageQuery query, CancellationToken ct);

    Task<BranchResponse?> GetAsync(int accountId, int branchId, CancellationToken ct);

    Task<IReadOnlyList<AuthBranchResponse>> ListForUserAsync(int accountId, IReadOnlySet<int>? allowedBranchIds, int? defaultBranchId, CancellationToken ct);

    Task<bool> ExistsAsync(int accountId, int branchId, CancellationToken ct);

    Task<bool> CodeExistsAsync(int accountId, string branchCode, int? excludeBranchId, CancellationToken ct);

    Task<int?> GetDefaultBranchIdAsync(int accountId, CancellationToken ct);

    Task<int> CountActiveAsync(int accountId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, BranchWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int branchId, BranchWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SetLocationAsync(int accountId, int branchId, decimal? latitude, decimal? longitude, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int branchId, int actingUserId, CancellationToken ct);

    Task ClearDefaultAsync(int accountId, int keepBranchId, int actingUserId, CancellationToken ct);
}
