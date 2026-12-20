namespace ECommerceSaaS.Shared.Models;

public sealed record TenantContext
{
    public required int AccountId { get; init; }

    public required int UserId { get; init; }

    public required int BranchId { get; init; }

    public byte UserType { get; init; }

    public bool HasAllBranches { get; init; }

    public IReadOnlySet<int> AllowedBranchIds { get; init; } = new HashSet<int>();

    public IReadOnlySet<string> Permissions { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public string? CorrelationId { get; init; }

    public bool IsGuest => UserId == 0;

    // A shopper, signed in or not. They get the whole shelf, never the shop's cost side.
    public bool IsCustomer => UserType == Constants.UserTypes.Customer;

    public bool HasPermission(string permissionCode) => Permissions.Contains(permissionCode);

    public bool CanAccessBranch(int branchId) =>
        branchId > 0 && (HasAllBranches || AllowedBranchIds.Contains(branchId));
}
