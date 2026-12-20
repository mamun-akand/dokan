using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.DTOs.Warehouses;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ECommerceSaaS.UnitTests;

public sealed class WarehouseServiceTests
{
    private readonly Mock<IWarehouseRepository> _warehouses = new();
    private readonly Mock<IBranchRepository> _branches = new();

    private WarehouseService CreateService() =>
        new(_warehouses.Object, _branches.Object, NullLogger<WarehouseService>.Instance);

    private static TenantContext Tenant(params int[] allowedBranchIds) => new()
    {
        AccountId = 1001,
        UserId = 7,
        BranchId = allowedBranchIds.FirstOrDefault(),
        AllowedBranchIds = allowedBranchIds.ToHashSet(),
        Permissions = new HashSet<string> { "warehouse.create" },
    };

    [Fact]
    public async Task A_warehouse_cannot_be_created_in_a_branch_the_caller_does_not_hold()
    {
        var request = new CreateWarehouseRequest { BranchId = 11, WarehouseCode = "W1", Name = "Store" };

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().CreateAsync(Tenant(10), request, default));
        _warehouses.Verify(w => w.CreateAsync(It.IsAny<int>(), It.IsAny<ECommerceSaaS.Application.Models.WarehouseWrite>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_warehouse_cannot_be_created_at_branch_zero()
    {
        var request = new CreateWarehouseRequest { BranchId = 0, WarehouseCode = "W1", Name = "Store" };

        await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(Tenant(10), request, default));
    }

    [Fact]
    public async Task Listing_another_branch_is_refused_rather_than_quietly_narrowed()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().SearchAsync(Tenant(10), 11, new PageQuery(), default));
    }
}

public sealed class UserServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Mock<IRoleRepository> _roles = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();

    private UserService CreateService() =>
        new(_users.Object, _branches.Object, _roles.Object, _passwordHasher.Object, NullLogger<UserService>.Instance);

    private static TenantContext Tenant(bool hasAllBranches, params string[] permissions) => new()
    {
        AccountId = 1001,
        UserId = 7,
        BranchId = 10,
        HasAllBranches = hasAllBranches,
        AllowedBranchIds = new HashSet<int> { 10 },
        Permissions = permissions.ToHashSet(),
    };

    private void TargetUserExists() =>
        _users.Setup(u => u.GetAsync(1001, 8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserResponse
            {
                UserId = 8,
                UserName = "staff",
                Email = "staff@noakhalistore.com",
                FullName = "Staff",
                HomeBranchId = 10,
                UserType = "Staff",
                IsActive = true,
            });

    [Fact]
    public async Task A_caller_cannot_grant_a_role_carrying_permissions_they_lack()
    {
        TargetUserExists();
        _roles.Setup(r => r.FilterExistingAsync(1001, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([3]);
        _roles.Setup(r => r.GetPermissionCodesForRolesAsync(1001, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(["user.read", "account.delete"]);

        var request = new AssignRolesRequest { RoleIds = [3] };

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().AssignRolesAsync(Tenant(false, "user.assign-role", "user.read"), 8, request, default));
        _users.Verify(u => u.ReplaceRolesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<int>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_role_id_from_another_account_is_reported_as_unknown()
    {
        TargetUserExists();
        _roles.Setup(r => r.FilterExistingAsync(1001, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var request = new AssignRolesRequest { RoleIds = [999] };

        await Assert.ThrowsAsync<ValidationException>(() => CreateService().AssignRolesAsync(Tenant(false, "user.assign-role"), 8, request, default));
    }

    [Fact]
    public async Task Only_an_all_branch_caller_can_grant_all_branches()
    {
        TargetUserExists();

        var request = new AssignBranchesRequest { AllBranches = true };

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().AssignBranchesAsync(Tenant(false, "user.assign-branch"), 8, request, default));
    }

    [Fact]
    public async Task Branches_the_caller_holds_can_be_granted()
    {
        TargetUserExists();
        _branches.Setup(b => b.ExistsAsync(1001, 10, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var request = new AssignBranchesRequest { BranchIds = [10] };

        await CreateService().AssignBranchesAsync(Tenant(false, "user.assign-branch"), 8, request, default);

        _users.Verify(u => u.ReplaceBranchGrantsAsync(1001, 8, It.Is<IReadOnlyList<ECommerceSaaS.Application.Models.BranchGrant>>(g => g.Count == 1 && g[0].BranchId == 10 && g[0].IsDefault), 7, It.IsAny<CancellationToken>()), Times.Once);
    }
}
