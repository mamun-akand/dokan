using ECommerceSaaS.Application.DTOs.Roles;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IPermissionRepository
{
    Task<IReadOnlyList<PermissionResponse>> ListAsync(CancellationToken ct);

    Task<IReadOnlyDictionary<string, int>> ResolveIdsAsync(IReadOnlyList<string> codes, CancellationToken ct);
}
