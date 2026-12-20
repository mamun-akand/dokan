using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ECommerceSaaS.UnitTests;

public sealed class TenantContextServiceTests
{
    private const int AccountId = 1001;
    private const int UserId = 7;

    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Guid _stamp = Guid.NewGuid();

    private TenantContextService CreateService() =>
        new(Mock.Of<IAccountRepository>(), _users.Object, _branches.Object, NullLogger<TenantContextService>.Instance);

    private TokenClaims Claims(bool hasAllBranches = false, params int[] allowedBranchIds) => new()
    {
        AccountId = AccountId,
        UserId = UserId,
        BranchId = 10,
        UserType = 1,
        SecurityStamp = _stamp,
        HasAllBranches = hasAllBranches,
        AllowedBranchIds = allowedBranchIds,
        Permissions = ["branch.read"],
    };

    private void UserIs(bool isActive = true, Guid? stamp = null) =>
        _users.Setup(u => u.GetSecurityStateAsync(AccountId, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserSecurityState(UserId, AccountId, 10, 1, stamp ?? _stamp, isActive));

    [Fact]
    public async Task Without_a_branch_header_the_token_branch_is_used()
    {
        UserIs();

        var tenant = await CreateService().ResolveAsync(Claims(false, 10, 11), null, null, default);

        Assert.Equal(10, tenant.BranchId);
        Assert.True(tenant.HasPermission("branch.read"));
    }

    [Fact]
    public async Task A_branch_the_user_holds_may_be_requested()
    {
        UserIs();

        var tenant = await CreateService().ResolveAsync(Claims(false, 10, 11), 11, null, default);

        Assert.Equal(11, tenant.BranchId);
    }

    [Fact]
    public async Task A_branch_the_user_does_not_hold_is_refused()
    {
        UserIs();

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().ResolveAsync(Claims(false, 10), 11, null, default));
    }

    [Fact]
    public async Task An_all_branch_user_is_still_confined_to_their_own_account()
    {
        UserIs();
        _branches.Setup(b => b.ExistsAsync(AccountId, 500, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().ResolveAsync(Claims(true), 500, null, default));
    }

    [Fact]
    public async Task A_stale_security_stamp_ends_the_session()
    {
        UserIs(stamp: Guid.NewGuid());

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().ResolveAsync(Claims(false, 10), null, null, default));
    }

    [Fact]
    public async Task A_deactivated_user_cannot_use_a_token_that_is_still_valid()
    {
        UserIs(isActive: false);

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().ResolveAsync(Claims(false, 10), null, null, default));
    }
}
