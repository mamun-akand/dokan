using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class ShopService : IShopService
{
    private readonly IAccountRepository _accounts;
    private readonly IBranchRepository _branches;
    private readonly ICatalogLookupRepository _catalog;

    public ShopService(IAccountRepository accounts, IBranchRepository branches, ICatalogLookupRepository catalog)
    {
        _accounts = accounts;
        _branches = branches;
        _catalog = catalog;
    }

    public async Task<ShopResponse> GetAsync(TenantContext tenant, CancellationToken ct)
    {
        var account = await _accounts.GetAsync(tenant.AccountId, ct) ?? throw new NotFoundException("Shop");
        var defaultBranchId = await _branches.GetDefaultBranchIdAsync(tenant.AccountId, ct);
        var branches = await _branches.ListForUserAsync(tenant.AccountId, null, defaultBranchId, ct);
        var terms = tenant.BranchId > 0 ? await _catalog.GetDeliveryTermsAsync(tenant.AccountId, tenant.BranchId, ct) : null;

        return new ShopResponse
        {
            AccountId = account.AccountId,
            Code = account.AccountCode,
            Name = account.Name,
            NameBn = account.NameBn,
            CurrencyCode = account.CurrencyCode,
            LogoUrl = account.LogoUrl,
            Phone = account.Phone,
            Branches = branches,
            ActiveBranchId = tenant.BranchId,
            DeliveryCharge = terms?.DeliveryCharge ?? 0m,
            FreeDeliveryAbove = terms?.FreeDeliveryAbove,
        };
    }
}
