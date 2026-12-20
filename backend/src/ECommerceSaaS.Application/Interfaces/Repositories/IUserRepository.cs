using ECommerceSaaS.Application.DTOs.Users;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<UserCredentials?> GetCredentialsAsync(int accountId, string userNameOrEmail, CancellationToken ct);

    Task<UserCredentials?> GetCredentialsByIdAsync(int accountId, int userId, CancellationToken ct);

    Task<UserSecurityState?> GetSecurityStateAsync(int accountId, int userId, CancellationToken ct);

    Task RecordLoginSuccessAsync(int accountId, int userId, DateTime nowUtc, CancellationToken ct);

    Task<int> RecordLoginFailureAsync(int accountId, int userId, int maxAttempts, TimeSpan lockoutDuration, DateTime nowUtc, CancellationToken ct);

    Task<IReadOnlyList<BranchGrant>> GetBranchGrantsAsync(int accountId, int userId, CancellationToken ct);

    Task<IReadOnlyList<string>> GetPermissionCodesAsync(int accountId, int userId, CancellationToken ct);

    Task<IReadOnlyList<string>> GetRoleCodesAsync(int accountId, int userId, CancellationToken ct);

    Task<IReadOnlyList<int>> GetRoleIdsAsync(int accountId, int userId, CancellationToken ct);

    Task<PagedResult<UserResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct);

    Task<UserResponse?> GetAsync(int accountId, int userId, CancellationToken ct);

    Task<bool> UserNameExistsAsync(int accountId, string userName, int? excludeUserId, CancellationToken ct);

    Task<bool> EmailExistsAsync(int accountId, string email, int? excludeUserId, CancellationToken ct);

    Task<bool> PhoneExistsAsync(int accountId, string phone, int? excludeUserId, CancellationToken ct);

    Task<UserCredentials?> GetCredentialsByEmailAsync(int accountId, string email, CancellationToken ct);

    Task SetEmailConfirmedAsync(int accountId, int userId, CancellationToken ct);

    Task SetPhoneAsync(int accountId, int userId, string phone, CancellationToken ct);

    Task StoreVerificationCodeAsync(int accountId, int userId, byte channel, string target, string code, DateTime expiresAt, CancellationToken ct);

    Task<bool> ConsumeVerificationCodeAsync(int accountId, int userId, byte channel, string code, DateTime nowUtc, CancellationToken ct);

    Task<int> CreateAsync(int accountId, NewUser user, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int userId, UserWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int userId, int actingUserId, CancellationToken ct);

    Task<bool> SetPasswordAsync(int accountId, int userId, string passwordHash, Guid newSecurityStamp, int actingUserId, CancellationToken ct);

    Task ReplaceBranchGrantsAsync(int accountId, int userId, IReadOnlyList<BranchGrant> grants, int actingUserId, CancellationToken ct);

    Task ReplaceRolesAsync(int accountId, int userId, IReadOnlyList<int> roleIds, int actingUserId, CancellationToken ct);
}
