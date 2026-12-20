using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;


public sealed class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _db;

    public AccountRepository(AppDbContext db) => _db = db;

    public async Task<AccountAuthInfo?> GetAuthInfoByCodeAsync(string accountCode, CancellationToken ct)
    {
        var query =
            from a in _db.Accounts.AsNoTracking()
            where a.AccountCode == accountCode && !a.IsDeleted
            select new AccountAuthInfo(a.AccountId, a.Name, a.NameBn, a.CurrencyCode, a.IsActive, a.Phone);

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<AccountResponse?> GetAsync(int accountId, CancellationToken ct)
    {
        var query =
            from a in _db.Accounts.AsNoTracking()
            where a.AccountId == accountId && !a.IsDeleted
            select new AccountResponse
            {
                AccountId = a.AccountId,
                AccountCode = a.AccountCode,
                Name = a.Name,
                NameBn = a.NameBn,
                LegalName = a.LegalName,
                Email = a.Email,
                Phone = a.Phone,
                AddressLine1 = a.AddressLine1,
                AddressLine2 = a.AddressLine2,
                City = a.City,
                State = a.State,
                PostalCode = a.PostalCode,
                CountryCode = a.CountryCode,
                CurrencyCode = a.CurrencyCode,
                TimeZoneId = a.TimeZoneId,
                LogoUrl = a.LogoUrl,
                IsActive = a.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> UpdateAsync(int accountId, AccountUpdate update, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from a in _db.Accounts
            where a.AccountId == accountId && !a.IsDeleted
            select a;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(a => a.Name, update.Name)
                .SetProperty(a => a.NameBn, update.NameBn)
                .SetProperty(a => a.LegalName, update.LegalName)
                .SetProperty(a => a.Email, update.Email)
                .SetProperty(a => a.Phone, update.Phone)
                .SetProperty(a => a.AddressLine1, update.AddressLine1)
                .SetProperty(a => a.AddressLine2, update.AddressLine2)
                .SetProperty(a => a.City, update.City)
                .SetProperty(a => a.State, update.State)
                .SetProperty(a => a.PostalCode, update.PostalCode)
                .SetProperty(a => a.CountryCode, update.CountryCode)
                .SetProperty(a => a.LogoUrl, update.LogoUrl)
                .SetProperty(a => a.TimeZoneId, update.TimeZoneId)
                .SetProperty(a => a.UpdatedAt, now)
                .SetProperty(a => a.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}
