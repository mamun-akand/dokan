using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ECommerceSaaS.UnitTests;

public sealed class AuthServiceTests
{
    private const int AccountId = 1001;
    private const int UserId = 7;

    private readonly Mock<IAccountRepository> _accounts = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Mock<IRoleRepository> _roles = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IJwtTokenGenerator> _jwt = new();
    private readonly DateTime _now = new(2026, 9, 11, 12, 0, 0, DateTimeKind.Utc);

    public AuthServiceTests()
    {
        _accounts.Setup(a => a.GetAuthInfoByCodeAsync("NGS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountAuthInfo(AccountId, "Noakhali General Store", null, "BDT", true));

        _users.Setup(u => u.GetBranchGrantsAsync(AccountId, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new BranchGrant(10, true), new BranchGrant(11, false)]);
        _users.Setup(u => u.GetPermissionCodesAsync(AccountId, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(["branch.read"]);
        _users.Setup(u => u.GetRoleCodesAsync(AccountId, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(["Staff"]);

        _branches.Setup(b => b.ListForUserAsync(AccountId, It.IsAny<IReadOnlySet<int>?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AuthBranchResponse(10, "Joar Shahara", null, true), new AuthBranchResponse(11, "Bashundhara", null, false)]);

        _jwt.Setup(j => j.Create(It.IsAny<AccessTokenRequest>()))
            .Returns(new AccessToken("token", _now.AddMinutes(15)));
    }

    private AuthService CreateService() => new(
        _accounts.Object, _users.Object, _branches.Object, _roles.Object, _refreshTokens.Object,
        _passwordHasher.Object, _jwt.Object, new AuthOptions(),
        Mock.Of<IVerificationSender>(), Mock.Of<IGoogleTokenVerifier>(), new FakeTimeProvider(_now), NullLogger<AuthService>.Instance);

    private static UserCredentials Credentials(DateTime? lockoutEndAt = null) => new()
    {
        UserId = UserId,
        AccountId = AccountId,
        HomeBranchId = 10,
        UserName = "staff",
        Email = "staff@noakhalistore.com",
        FullName = "Staff Member",
        PasswordHash = "hash",
        SecurityStamp = Guid.NewGuid(),
        UserType = 1,
        IsActive = true,
        AccessFailedCount = 0,
        LockoutEndAt = lockoutEndAt,
    };

    [Fact]
    public async Task Login_with_the_right_password_binds_the_session_to_the_default_branch()
    {
        _users.Setup(u => u.GetCredentialsAsync(AccountId, "staff", It.IsAny<CancellationToken>())).ReturnsAsync(Credentials());
        _passwordHasher.Setup(p => p.Verify("hash", "Admin@123")).Returns(PasswordVerification.Success);

        var session = await CreateService().LoginAsync(
            new LoginRequest { AccountCode = "NGS", UserNameOrEmail = "staff", Password = "Admin@123" }, null, default);

        Assert.Equal(10, session.ActiveBranchId);
        Assert.False(session.HasAllBranches);
        Assert.Equal(["branch.read"], session.Permissions);
        _users.Verify(u => u.RecordLoginSuccessAsync(AccountId, UserId, _now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_counted_and_says_nothing_useful()
    {
        _users.Setup(u => u.GetCredentialsAsync(AccountId, "staff", It.IsAny<CancellationToken>())).ReturnsAsync(Credentials());
        _passwordHasher.Setup(p => p.Verify("hash", "wrong")).Returns(PasswordVerification.Failed);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().LoginAsync(
            new LoginRequest { AccountCode = "NGS", UserNameOrEmail = "staff", Password = "wrong" }, null, default));

        Assert.Equal("Invalid credentials", ex.Message);
        _users.Verify(u => u.RecordLoginFailureAsync(AccountId, UserId, 5, TimeSpan.FromMinutes(15), _now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_to_an_unknown_account_still_verifies_a_password()
    {
        _accounts.Setup(a => a.GetAuthInfoByCodeAsync("NOSUCH", It.IsAny<CancellationToken>())).ReturnsAsync((AccountAuthInfo?)null);
        _passwordHasher.Setup(p => p.Hash(It.IsAny<string>())).Returns("dummy-hash");

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().LoginAsync(
            new LoginRequest { AccountCode = "NOSUCH", UserNameOrEmail = "staff", Password = "Admin@123" }, null, default));

        _passwordHasher.Verify(p => p.Verify(It.IsAny<string>(), "Admin@123"), Times.Once);
    }

    [Fact]
    public async Task A_locked_out_user_is_refused_without_the_password_being_checked()
    {
        _users.Setup(u => u.GetCredentialsAsync(AccountId, "staff", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Credentials(_now.AddMinutes(5)));

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().LoginAsync(
            new LoginRequest { AccountCode = "NGS", UserNameOrEmail = "staff", Password = "Admin@123" }, null, default));

        _passwordHasher.Verify(p => p.Verify("hash", It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task A_replayed_refresh_token_revokes_every_token_the_user_has()
    {
        // Swapped ten minutes ago: well past the grace for a phone's own double send - treated as stolen.
        var spent = new StoredRefreshToken(5, AccountId, 10, UserId, "hash", _now.AddDays(1), _now.AddMinutes(-10));
        _refreshTokens.Setup(r => r.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(spent);

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "whatever" }, null, default));

        _refreshTokens.Verify(r => r.RevokeAllForUserAsync(AccountId, UserId, _now, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_refresh_token_used_again_within_seconds_gets_a_new_session_instead_of_a_sign_out()
    {
        // Two refreshes sent at once by the same phone, or a reply lost on a weak signal: the second
        // arrives just after the first swapped the token. The user must stay signed in.
        var justSwapped = new StoredRefreshToken(5, AccountId, 10, UserId, "hash", _now.AddDays(1), _now.AddSeconds(-20));
        _refreshTokens.Setup(r => r.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(justSwapped);
        _accounts.Setup(a => a.GetAsync(AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ECommerceSaaS.Application.DTOs.Accounts.AccountResponse
            {
                AccountId = AccountId,
                AccountCode = "NGS",
                Name = "Noakhali General Store",
                CurrencyCode = "BDT",
                TimeZoneId = "Asia/Dhaka",
                IsActive = true,
            });
        _users.Setup(u => u.GetCredentialsByIdAsync(AccountId, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(Credentials());

        var session = await CreateService().RefreshAsync(new RefreshTokenRequest { RefreshToken = "whatever" }, null, default);

        Assert.Equal("token", session.AccessToken);
        Assert.False(string.IsNullOrEmpty(session.RefreshToken));
        _refreshTokens.Verify(r => r.RevokeAllForUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Sessions_last_half_a_year_unless_the_user_signs_out() =>
        Assert.Equal(TimeSpan.FromDays(180), new AuthOptions().RefreshTokenLifetime);

    [Fact]
    public async Task Switching_to_a_branch_the_user_does_not_hold_is_refused()
    {
        _accounts.Setup(a => a.GetAsync(AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ECommerceSaaS.Application.DTOs.Accounts.AccountResponse
            {
                AccountId = AccountId,
                AccountCode = "NGS",
                Name = "Noakhali General Store",
                CurrencyCode = "BDT",
                TimeZoneId = "Asia/Dhaka",
                IsActive = true,
            });
        _users.Setup(u => u.GetCredentialsByIdAsync(AccountId, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(Credentials());

        var tenant = new ECommerceSaaS.Shared.Models.TenantContext { AccountId = AccountId, UserId = UserId, BranchId = 10 };

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().SwitchBranchAsync(
            tenant, new SwitchBranchRequest { BranchId = 99 }, null, default));
    }
}

internal sealed class FakeTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FakeTimeProvider(DateTime utcNow) => _now = new DateTimeOffset(utcNow);

    public override DateTimeOffset GetUtcNow() => _now;
}
