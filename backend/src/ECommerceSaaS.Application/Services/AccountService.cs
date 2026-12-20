using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class AccountService : IAccountService
{
    private readonly IAccountRepository _accounts;

    public AccountService(IAccountRepository accounts) => _accounts = accounts;

    public async Task<AccountResponse> GetCurrentAsync(TenantContext tenant, CancellationToken ct) =>
        await _accounts.GetAsync(tenant.AccountId, ct) ?? throw new NotFoundException("Account");

    public async Task<AccountResponse> UpdateCurrentAsync(
        TenantContext tenant,
        UpdateAccountRequest request,
        CancellationToken ct)
    {
        var update = new AccountUpdate
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            LegalName = Clean(request.LegalName),
            Email = Clean(request.Email),
            Phone = Clean(request.Phone),
            AddressLine1 = Clean(request.AddressLine1),
            AddressLine2 = Clean(request.AddressLine2),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            CountryCode = Clean(request.CountryCode)?.ToUpperInvariant(),
            LogoUrl = Clean(request.LogoUrl),
            TimeZoneId = request.TimeZoneId.Trim(),
        };

        if (!await _accounts.UpdateAsync(tenant.AccountId, update, tenant.UserId, ct))
        {
            throw new NotFoundException("Account");
        }

        return await _accounts.GetAsync(tenant.AccountId, ct) ?? throw new NotFoundException("Account");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
