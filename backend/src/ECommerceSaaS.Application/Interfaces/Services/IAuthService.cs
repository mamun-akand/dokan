using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthSessionResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct);

    Task<AuthSessionResponse> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct);

    Task<AuthSessionResponse> GoogleSignInAsync(GoogleSignInRequest request, string? ip, CancellationToken ct);

    Task<VerificationResponse> SendEmailCodeAsync(TenantContext tenant, CancellationToken ct);

    Task<CurrentUserResponse> SetPhoneAsync(TenantContext tenant, SetPhoneRequest request, CancellationToken ct);

    Task VerifyEmailAsync(TenantContext tenant, VerifyCodeRequest request, CancellationToken ct);

    Task<AuthSessionResponse> RefreshAsync(RefreshTokenRequest request, string? ip, CancellationToken ct);

    Task LogoutAsync(TenantContext tenant, RefreshTokenRequest request, string? ip, CancellationToken ct);

    Task<CurrentUserResponse> GetCurrentAsync(TenantContext tenant, CancellationToken ct);

    Task<AuthSessionResponse> SwitchBranchAsync(TenantContext tenant, SwitchBranchRequest request, string? ip, CancellationToken ct);

    Task ChangePasswordAsync(TenantContext tenant, ChangePasswordRequest request, string? ip, CancellationToken ct);
}
