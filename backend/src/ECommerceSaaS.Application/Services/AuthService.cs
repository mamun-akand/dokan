using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class AuthService : IAuthService
{
    private static string? _dummyHash;

    /// <summary>How long after a refresh token was swapped it may still be used once more (see RefreshAsync).</summary>
    private static readonly TimeSpan RefreshReuseGrace = TimeSpan.FromMinutes(2);

    private readonly IAccountRepository _accounts;
    private readonly IUserRepository _users;
    private readonly IBranchRepository _branches;
    private readonly IRoleRepository _roles;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwt;
    private readonly AuthOptions _options;
    private readonly IVerificationSender _sender;
    private readonly IGoogleTokenVerifier _google;
    private readonly TimeProvider _clock;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IAccountRepository accounts, IUserRepository users, IBranchRepository branches, IRoleRepository roles,
        IRefreshTokenRepository refreshTokens, IPasswordHasher passwordHasher, IJwtTokenGenerator jwt, AuthOptions options,
        IVerificationSender sender, IGoogleTokenVerifier google, TimeProvider clock, ILogger<AuthService> logger)
    {
        _sender = sender;
        _google = google;
        _accounts = accounts;
        _users = users;
        _branches = branches;
        _roles = roles;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
        _options = options;
        _clock = clock;
        _logger = logger;
    }

    private string DummyHash => _dummyHash ??= _passwordHasher.Hash(Guid.NewGuid().ToString("N"));

    public async Task<AuthSessionResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var accountCode = request.AccountCode.Trim();
        var login = request.UserNameOrEmail.Trim();

        var account = await _accounts.GetAuthInfoByCodeAsync(accountCode, ct);

        if (account is null || !account.IsActive)
        {
            _passwordHasher.Verify(DummyHash, request.Password);
            _logger.LogWarning("Login failed: unknown or inactive account code {AccountCode} from {Ip}", accountCode, ip);
            throw new UnauthorizedException();
        }

        var user = await _users.GetCredentialsAsync(account.AccountId, login, ct);

        if (user is null || !user.IsActive)
        {
            _passwordHasher.Verify(DummyHash, request.Password);
            _logger.LogWarning("Login failed: unknown or inactive user in account {AccountId} from {Ip}", account.AccountId, ip);
            throw new UnauthorizedException();
        }

        if (user.LockoutEndAt is { } lockoutEnd && lockoutEnd > now)
        {
            _logger.LogWarning("Login refused: user {UserId} is locked out until {LockoutEnd}", user.UserId, lockoutEnd);
            throw new UnauthorizedException();
        }

        if (_passwordHasher.Verify(user.PasswordHash, request.Password) == PasswordVerification.Failed)
        {
            var failures = await _users.RecordLoginFailureAsync(account.AccountId, user.UserId, _options.MaxFailedAccessAttempts, _options.LockoutDuration, now, ct);
            _logger.LogWarning("Login failed: bad password for user {UserId} from {Ip} (failure {Count} of {Max})", user.UserId, ip, failures, _options.MaxFailedAccessAttempts);
            throw new UnauthorizedException();
        }

        await _users.RecordLoginSuccessAsync(account.AccountId, user.UserId, now, ct);
        _logger.LogInformation("Login succeeded for user {UserId} of account {AccountId}", user.UserId, account.AccountId);

        return await BuildSessionAsync(account, user, null, ip, now, ct);
    }

    public async Task<AuthSessionResponse> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var email = Clean(request.Email)?.ToLowerInvariant();
        var phone = NormalisePhone(request.Phone);

        if (email is null && phone is null)
        {
            throw new ValidationException("An email or a phone number is required");
        }

        var account = await _accounts.GetAuthInfoByCodeAsync(request.AccountCode.Trim(), ct);

        if (account is null || !account.IsActive)
        {
            throw new NotFoundException("Shop");
        }

        if (email is not null && await _users.EmailExistsAsync(account.AccountId, email, null, ct))
        {
            throw new ConflictException("An account with this email already exists - sign in instead");
        }

        if (phone is not null && await _users.PhoneExistsAsync(account.AccountId, phone, null, ct))
        {
            throw new ConflictException("An account with this phone number already exists - sign in instead");
        }

        var userId = await CreateCustomerAsync(account, request.FullName.Trim(), email, phone, _passwordHasher.Hash(request.Password), ct);
        var credentials = await _users.GetCredentialsByIdAsync(account.AccountId, userId, ct) ?? throw new NotFoundException("User");
        _logger.LogInformation("Customer {UserId} registered on account {AccountId}", userId, account.AccountId);

        var session = await BuildSessionAsync(account, credentials, null, ip, now, ct);

        return email is null ? session : session with { Verification = await IssueCodeAsync(account.AccountId, userId, email, now, ct) };
    }

    public async Task<AuthSessionResponse> GoogleSignInAsync(GoogleSignInRequest request, string? ip, CancellationToken ct)
    {
        if (!_google.IsConfigured)
        {
            throw new ConflictException("Google sign-in is not set up for this shop yet");
        }

        var identity = await _google.VerifyAsync(request.IdToken, ct) ?? throw new UnauthorizedException("Google could not confirm this sign-in");

        if (!identity.EmailVerified)
        {
            throw new UnauthorizedException("This Google account has no verified email");
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        var account = await _accounts.GetAuthInfoByCodeAsync(request.AccountCode.Trim(), ct);

        if (account is null || !account.IsActive)
        {
            throw new NotFoundException("Shop");
        }

        var email = identity.Email.ToLowerInvariant();
        var user = await _users.GetCredentialsByEmailAsync(account.AccountId, email, ct);

        if (user is null)
        {
            var userId = await CreateCustomerAsync(account, identity.Name ?? email.Split('@')[0], email, null, _passwordHasher.Hash(Guid.NewGuid().ToString("N")), ct);
            await _users.SetEmailConfirmedAsync(account.AccountId, userId, ct);
            user = await _users.GetCredentialsByIdAsync(account.AccountId, userId, ct) ?? throw new NotFoundException("User");
            _logger.LogInformation("Customer {UserId} registered on account {AccountId} via Google", userId, account.AccountId);
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedException("This account is not active");
        }

        await _users.RecordLoginSuccessAsync(account.AccountId, user.UserId, now, ct);

        return await BuildSessionAsync(account, user, null, ip, now, ct);
    }

    public async Task<VerificationResponse> SendEmailCodeAsync(TenantContext tenant, CancellationToken ct)
    {
        var user = await _users.GetCredentialsByIdAsync(tenant.AccountId, tenant.UserId, ct) ?? throw new NotFoundException("User");

        if (string.IsNullOrEmpty(user.Email))
        {
            throw new ValidationException("This account has no email to verify");
        }

        return await IssueCodeAsync(tenant.AccountId, tenant.UserId, user.Email, _clock.GetUtcNow().UtcDateTime, ct);
    }

    public async Task<CurrentUserResponse> SetPhoneAsync(TenantContext tenant, SetPhoneRequest request, CancellationToken ct)
    {
        var phone = NormalisePhone(request.Phone) ?? throw new ValidationException("phone", "Enter a valid phone number");

        if (await _users.PhoneExistsAsync(tenant.AccountId, phone, tenant.UserId, ct))
        {
            throw new ConflictException("This phone number belongs to another account in this shop");
        }

        await _users.SetPhoneAsync(tenant.AccountId, tenant.UserId, phone, ct);

        return await GetCurrentAsync(tenant, ct);
    }

    public async Task VerifyEmailAsync(TenantContext tenant, VerifyCodeRequest request, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        if (!await _users.ConsumeVerificationCodeAsync(tenant.AccountId, tenant.UserId, VerificationChannels.Email, request.Code.Trim(), now, ct))
        {
            throw new ValidationException("code", "That code is not right or has expired");
        }

        await _users.SetEmailConfirmedAsync(tenant.AccountId, tenant.UserId, ct);
    }

    private async Task<int> CreateCustomerAsync(AccountAuthInfo account, string fullName, string? email, string? phone, string passwordHash, CancellationToken ct)
    {
        var defaultBranchId = await _branches.GetDefaultBranchIdAsync(account.AccountId, ct);

        var write = new UserWrite
        {
            UserName = await ProposeUserNameAsync(account.AccountId, email ?? phone!, ct),
            Email = email,
            Phone = phone,
            FullName = fullName,
            HomeBranchId = defaultBranchId ?? 0,
            UserType = UserTypes.Customer,
        };

        var userId = await _users.CreateAsync(account.AccountId, new NewUser(write, passwordHash), 0, ct);

        if (defaultBranchId is { } branchId)
        {
            await _users.ReplaceBranchGrantsAsync(account.AccountId, userId, [new BranchGrant(branchId, true)], 0, ct);
        }

        var customerRole = await _roles.GetByCodeAsync(account.AccountId, RoleCodes.Customer, ct);

        if (customerRole is not null)
        {
            await _users.ReplaceRolesAsync(account.AccountId, userId, [customerRole.RoleId], 0, ct);
        }
        else
        {
            _logger.LogWarning("Account {AccountId} has no {RoleCode} role; user {UserId} registered without one", account.AccountId, RoleCodes.Customer, userId);
        }

        return userId;
    }

    private async Task<VerificationResponse> IssueCodeAsync(int accountId, int userId, string email, DateTime now, CancellationToken ct)
    {
        var code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var expiresAt = now.AddMinutes(10);

        await _users.StoreVerificationCodeAsync(accountId, userId, VerificationChannels.Email, email, code, expiresAt, ct);
        var sent = await _sender.SendAsync("email", email, code, ct);

        return new VerificationResponse
        {
            Channel = "email",
            Target = email,
            ExpiresAt = expiresAt,
            DevCode = !sent && _options.RevealVerificationCodes ? code : null,
        };
    }

    private static string? NormalisePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());

        return digits.Length < 8 ? throw new ValidationException("phone", "Enter a valid phone number") : digits;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<AuthSessionResponse> RefreshAsync(RefreshTokenRequest request, string? ip, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var stored = await _refreshTokens.GetByHashAsync(RefreshTokenGenerator.Hash(request.RefreshToken), ct);

        if (stored is null)
        {
            throw new UnauthorizedException("Invalid refresh token");
        }

        // Used again moments after it was swapped: the same phone sending two refreshes at once, or a
        // reply lost on a weak signal. That is not theft - give it a fresh session instead of signing
        // the user out everywhere. A replay after the grace window is still treated as stolen.
        if (stored.RevokedAt is not null && now - stored.RevokedAt.Value <= RefreshReuseGrace && stored.ExpiresAt > now)
        {
            _logger.LogInformation("Refresh token for user {UserId} reused {Seconds}s after rotation; within grace", stored.UserId, (int)(now - stored.RevokedAt.Value).TotalSeconds);
        }
        else if (stored.RevokedAt is not null)
        {
            var revoked = await _refreshTokens.RevokeAllForUserAsync(stored.AccountId, stored.UserId, now, ip, ct);
            _logger.LogWarning("Refresh token replay for user {UserId} from {Ip}; revoked {Count} tokens", stored.UserId, ip, revoked);
            throw new UnauthorizedException("Invalid refresh token");
        }

        if (stored.ExpiresAt <= now)
        {
            throw new UnauthorizedException("Invalid refresh token");
        }

        var account = await _accounts.GetAsync(stored.AccountId, ct);
        var user = await _users.GetCredentialsByIdAsync(stored.AccountId, stored.UserId, ct);

        if (account is null || !account.IsActive || user is null || !user.IsActive)
        {
            throw new UnauthorizedException("Invalid refresh token");
        }

        var authInfo = new AccountAuthInfo(account.AccountId, account.Name, account.NameBn, account.CurrencyCode, account.IsActive, account.Phone);

        return await BuildSessionAsync(authInfo, user, stored.BranchId, ip, now, ct, stored);
    }

    public async Task LogoutAsync(TenantContext tenant, RefreshTokenRequest request, string? ip, CancellationToken ct)
    {
        var stored = await _refreshTokens.GetByHashAsync(RefreshTokenGenerator.Hash(request.RefreshToken), ct);

        if (stored is null || stored.AccountId != tenant.AccountId || stored.UserId != tenant.UserId)
        {
            return;
        }

        await _refreshTokens.RevokeAsync(stored.RefreshTokenId, _clock.GetUtcNow().UtcDateTime, ip, ct);
        _logger.LogInformation("User {UserId} of account {AccountId} logged out", tenant.UserId, tenant.AccountId);
    }

    public async Task<CurrentUserResponse> GetCurrentAsync(TenantContext tenant, CancellationToken ct)
    {
        var account = await _accounts.GetAsync(tenant.AccountId, ct) ?? throw new NotFoundException("Account");
        var user = await _users.GetCredentialsByIdAsync(tenant.AccountId, tenant.UserId, ct) ?? throw new NotFoundException("User");
        var scope = await LoadScopeAsync(tenant.AccountId, tenant.UserId, ct);
        var branches = await _branches.ListForUserAsync(tenant.AccountId, scope.HasAllBranches ? null : scope.AllowedBranchIds, scope.DefaultBranchId, ct);

        return new CurrentUserResponse
        {
            User = new AuthUserResponse(user.UserId, user.FullName, user.Email ?? string.Empty, user.Phone, UserTypes.ToName(user.UserType)),
            Account = new AuthAccountResponse(account.AccountId, account.Name, account.NameBn, account.CurrencyCode, account.Phone),
            Roles = scope.RoleCodes,
            Permissions = scope.Permissions,
            Branches = branches,
            HasAllBranches = scope.HasAllBranches,
            ActiveBranchId = tenant.BranchId,
        };
    }

    public async Task<AuthSessionResponse> SwitchBranchAsync(TenantContext tenant, SwitchBranchRequest request, string? ip, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var account = await _accounts.GetAsync(tenant.AccountId, ct) ?? throw new NotFoundException("Account");
        var user = await _users.GetCredentialsByIdAsync(tenant.AccountId, tenant.UserId, ct) ?? throw new NotFoundException("User");
        var authInfo = new AccountAuthInfo(account.AccountId, account.Name, account.NameBn, account.CurrencyCode, account.IsActive, account.Phone);

        return await BuildSessionAsync(authInfo, user, request.BranchId, ip, now, ct);
    }

    public async Task ChangePasswordAsync(TenantContext tenant, ChangePasswordRequest request, string? ip, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var user = await _users.GetCredentialsByIdAsync(tenant.AccountId, tenant.UserId, ct) ?? throw new NotFoundException("User");

        if (_passwordHasher.Verify(user.PasswordHash, request.CurrentPassword) == PasswordVerification.Failed)
        {
            _logger.LogWarning("Password change refused for user {UserId}: current password wrong", tenant.UserId);
            throw new UnauthorizedException("Current password is incorrect");
        }

        await _users.SetPasswordAsync(tenant.AccountId, tenant.UserId, _passwordHasher.Hash(request.NewPassword), Guid.NewGuid(), tenant.UserId, ct);
        var revoked = await _refreshTokens.RevokeAllForUserAsync(tenant.AccountId, tenant.UserId, now, ip, ct);

        _logger.LogInformation("Password changed for user {UserId}; {Count} refresh tokens revoked", tenant.UserId, revoked);
    }

    private sealed record UserScope(bool HasAllBranches, IReadOnlySet<int> AllowedBranchIds, int? DefaultBranchId,
        IReadOnlyList<string> Permissions, IReadOnlyList<string> RoleCodes);

    private async Task<UserScope> LoadScopeAsync(int accountId, int userId, CancellationToken ct)
    {
        var grants = await _users.GetBranchGrantsAsync(accountId, userId, ct);
        var permissions = await _users.GetPermissionCodesAsync(accountId, userId, ct);
        var roleCodes = await _users.GetRoleCodesAsync(accountId, userId, ct);

        var hasAll = grants.Any(g => g.BranchId == 0);
        var allowed = grants.Where(g => g.BranchId > 0).Select(g => g.BranchId).ToHashSet();
        var defaultBranchId = grants.FirstOrDefault(g => g.IsDefault && g.BranchId > 0)?.BranchId;

        return new UserScope(hasAll, allowed, defaultBranchId, permissions, roleCodes);
    }

    private async Task<AuthSessionResponse> BuildSessionAsync(AccountAuthInfo account, UserCredentials user, int? requestedBranchId,
        string? ip, DateTime now, CancellationToken ct, StoredRefreshToken? rotating = null)
    {
        var scope = await LoadScopeAsync(account.AccountId, user.UserId, ct);
        var branches = await _branches.ListForUserAsync(account.AccountId, scope.HasAllBranches ? null : scope.AllowedBranchIds, scope.DefaultBranchId, ct);
        var activeBranchId = await ResolveActiveBranchAsync(account.AccountId, user, scope, branches, requestedBranchId, ct);

        var access = _jwt.Create(new AccessTokenRequest
        {
            AccountId = account.AccountId,
            UserId = user.UserId,
            BranchId = activeBranchId,
            UserType = user.UserType,
            SecurityStamp = user.SecurityStamp,
            HasAllBranches = scope.HasAllBranches,
            AllowedBranchIds = scope.HasAllBranches ? [] : scope.AllowedBranchIds.ToArray(),
            Permissions = scope.Permissions,
            RoleCodes = scope.RoleCodes,
        });

        var (refreshToken, refreshHash) = RefreshTokenGenerator.Create();

        if (rotating is not null)
        {
            await _refreshTokens.RotateAsync(rotating.RefreshTokenId, refreshHash, now, ip, ct);
        }

        var expiresAt = now.Add(_options.RefreshTokenLifetime);
        await _refreshTokens.CreateAsync(new NewRefreshToken(account.AccountId, activeBranchId, user.UserId, refreshHash, expiresAt, ip), ct);

        return new AuthSessionResponse
        {
            AccessToken = access.Token,
            RefreshToken = refreshToken,
            ExpiresAt = access.ExpiresAtUtc,
            User = new AuthUserResponse(user.UserId, user.FullName, user.Email ?? string.Empty, user.Phone, UserTypes.ToName(user.UserType)),
            Account = new AuthAccountResponse(account.AccountId, account.Name, account.NameBn, account.CurrencyCode, account.Phone),
            Roles = scope.RoleCodes,
            Permissions = scope.Permissions,
            Branches = branches,
            HasAllBranches = scope.HasAllBranches,
            ActiveBranchId = activeBranchId,
        };
    }

    private async Task<int> ResolveActiveBranchAsync(int accountId, UserCredentials user, UserScope scope,
        IReadOnlyList<AuthBranchResponse> branches, int? requestedBranchId, CancellationToken ct)
    {
        if (requestedBranchId is { } requested && requested > 0)
        {
            var allowed = scope.HasAllBranches
                ? await _branches.ExistsAsync(accountId, requested, ct)
                : scope.AllowedBranchIds.Contains(requested);

            if (!allowed)
            {
                _logger.LogWarning("Branch access denied: user {UserId} asked for branch {BranchId}", user.UserId, requested);
                throw new ForbiddenException("You do not have access to this branch");
            }

            return requested;
        }

        if (scope.DefaultBranchId is { } defaultBranch)
        {
            return defaultBranch;
        }

        if (user.HomeBranchId > 0 && branches.Any(b => b.BranchId == user.HomeBranchId))
        {
            return user.HomeBranchId;
        }

        return branches.FirstOrDefault(b => b.IsDefault)?.BranchId ?? branches.FirstOrDefault()?.BranchId ?? 0;
    }

    private async Task<string> ProposeUserNameAsync(int accountId, string email, CancellationToken ct)
    {
        var localPart = email.Split('@')[0];
        var cleaned = new string(localPart.Where(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_').ToArray());
        var baseName = string.IsNullOrWhiteSpace(cleaned) ? "customer" : cleaned.ToLowerInvariant();

        if (baseName.Length > 90)
        {
            baseName = baseName[..90];
        }

        for (var suffix = 1; suffix <= 50; suffix++)
        {
            var candidate = suffix == 1 ? baseName : $"{baseName}{suffix}";

            if (!await _users.UserNameExistsAsync(accountId, candidate, null, ct))
            {
                return candidate;
            }
        }

        return $"{baseName}-{Guid.NewGuid().ToString("N")[..8]}";
    }
}
