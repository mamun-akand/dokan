using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public sealed record TokenClaims
{
    public required int AccountId { get; init; }
    public required int UserId { get; init; }
    public required int BranchId { get; init; }
    public required byte UserType { get; init; }
    public required Guid SecurityStamp { get; init; }
    public required bool HasAllBranches { get; init; }
    public required IReadOnlyList<int> AllowedBranchIds { get; init; }
    public required IReadOnlyList<string> Permissions { get; init; }
}

public interface ITenantContextService
{
    Task<TenantContext> ResolveAsync(TokenClaims claims, int? requestedBranchId, string? correlationId, CancellationToken ct);

    Task<TenantContext> ResolveGuestAsync(string shopCode, int? requestedBranchId, string? correlationId, CancellationToken ct);
}
