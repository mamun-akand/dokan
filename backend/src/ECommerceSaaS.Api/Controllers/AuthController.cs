using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly IAuthService _auth;
    private readonly IPushService _push;

    public AuthController(IAuthService auth, IPushService push)
    {
        _auth = auth;
        _push = push;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<AuthSessionResponse>>> Register(RegisterRequest request, CancellationToken ct)
    {
        var session = await _auth.RegisterAsync(request, ClientIp, ct);

        return Ok(Success(session, "Registration successful"));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<AuthSessionResponse>>> Login(LoginRequest request, CancellationToken ct)
    {
        var session = await _auth.LoginAsync(request, ClientIp, ct);

        return Ok(Success(session, "Login successful"));
    }

    [HttpPost("google")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<AuthSessionResponse>>> Google(GoogleSignInRequest request, CancellationToken ct)
    {
        var session = await _auth.GoogleSignInAsync(request, ClientIp, ct);

        return Ok(Success(session, "Login successful"));
    }

    [HttpPost("send-code")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<VerificationResponse>>> SendCode(CancellationToken ct) =>
        Ok(Success(await _auth.SendEmailCodeAsync(Tenant, ct), "Code sent"));

    [HttpPut("phone")]
    public async Task<ActionResult<ApiResponse<CurrentUserResponse>>> SetPhone(SetPhoneRequest request, CancellationToken ct) =>
        Ok(Success(await _auth.SetPhoneAsync(Tenant, request, ct), "Phone number saved"));

    [HttpPut("device")]
    public async Task<ActionResult<ApiResponse<string>>> RegisterDevice(RegisterDeviceRequest request, CancellationToken ct)
    {
        await _push.RegisterDeviceAsync(Tenant, request, ct);

        return Ok(Success("Device registered"));
    }

    [HttpDelete("device")]
    public async Task<ActionResult<ApiResponse<string>>> ForgetDevice(ForgetDeviceRequest request, CancellationToken ct)
    {
        await _push.ForgetDeviceAsync(Tenant, request, ct);

        return Ok(Success("Device forgotten"));
    }

    [HttpPost("verify-code")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<string>>> VerifyCode(VerifyCodeRequest request, CancellationToken ct)
    {
        await _auth.VerifyEmailAsync(Tenant, request, ct);

        return Ok(Success("Email confirmed"));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("refresh")]
    public async Task<ActionResult<ApiResponse<AuthSessionResponse>>> Refresh(RefreshTokenRequest request, CancellationToken ct)
    {
        var session = await _auth.RefreshAsync(request, ClientIp, ct);

        return Ok(Success(session, "Token refreshed"));
    }

    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<string>>> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await _auth.LogoutAsync(Tenant, request, ClientIp, ct);

        return Ok(Success("Logged out"));
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<CurrentUserResponse>>> Me(CancellationToken ct)
    {
        return Ok(Success(await _auth.GetCurrentAsync(Tenant, ct)));
    }

    [HttpPost("switch-branch")]
    public async Task<ActionResult<ApiResponse<AuthSessionResponse>>> SwitchBranch(SwitchBranchRequest request, CancellationToken ct)
    {
        var session = await _auth.SwitchBranchAsync(Tenant, request, ClientIp, ct);

        return Ok(Success(session, "Branch switched"));
    }

    [HttpPost("change-password")]
    public async Task<ActionResult<ApiResponse<string>>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await _auth.ChangePasswordAsync(Tenant, request, ClientIp, ct);

        return Ok(Success("Password changed. Please sign in again."));
    }
}
