using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;


public interface IAccountRepository
{
    Task<AccountAuthInfo?> GetAuthInfoByCodeAsync(string accountCode, CancellationToken ct);

    Task<AccountResponse?> GetAsync(int accountId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, AccountUpdate update, int actingUserId, CancellationToken ct);
}
