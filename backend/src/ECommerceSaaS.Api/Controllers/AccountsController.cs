using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/accounts")]
public sealed class AccountsController : ApiControllerBase
{
    private readonly IAccountService _accounts;

    public AccountsController(IAccountService accounts) => _accounts = accounts;

    [HttpGet("current")]
    public async Task<ActionResult<ApiResponse<AccountResponse>>> GetCurrent(CancellationToken ct)
    {
        return Ok(Success(await _accounts.GetCurrentAsync(Tenant, ct)));
    }

    [HttpPut("current")]
    [RequirePermission(PermissionCodes.AccountUpdate)]
    public async Task<ActionResult<ApiResponse<AccountResponse>>> UpdateCurrent(UpdateAccountRequest request, CancellationToken ct)
    {
        return Ok(Success(await _accounts.UpdateCurrentAsync(Tenant, request, ct), "Account updated"));
    }
}
