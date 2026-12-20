using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Checks an item - new or saved - against every source before staff trust it: is the barcode right and
/// not already on another item, is the name the product the barcode belongs to, the size, the brand, is
/// there a picture to use. Read-only: the app offers each fix, staff choose.
/// </summary>
public sealed class ItemCheckService : IItemCheckService
{
    private readonly IItemScanRepository _scan;
    private readonly ProductEvidence _evidence;
    private readonly IBrandRepository _brands;

    public ItemCheckService(IItemScanRepository scan, ProductEvidence evidence, IBrandRepository brands)
    {
        _scan = scan;
        _evidence = evidence;
        _brands = brands;
    }

    public async Task<ProductCheckResponse> CheckAsync(TenantContext tenant, ItemCheckRequest request, CancellationToken ct)
    {
        var typed = (request.Barcode ?? string.Empty).Trim();
        var key = BarcodeKey.Normalise(typed);
        var shared = key is not null && BarcodeKey.HasValidCheckDigit(key) && !BarcodeKey.IsStoreOnly(key);

        var evidence = shared ? await _evidence.GatherAsync(tenant.AccountId, key!, null, askOutside: true, ct) : [];
        var duplicates = typed.Length > 0
            ? await _scan.ListItemsWithBarcodeAsync(tenant.AccountId, BarcodeKey.Spellings(typed), request.ItemId, ct)
            : [];
        var brands = await _brands.ListAsync(tenant.AccountId, true, ct);
        var brandId = request.BrandId ?? 0;

        return ProductVerifier.Verify(new VerifyInput
        {
            Typed = typed,
            Evidence = evidence,
            Duplicates = duplicates,
            Brands = brands,
            Entered = string.IsNullOrWhiteSpace(request.Name) ? null : new EnteredItem
            {
                Name = request.Name.Trim(),
                BrandId = brandId,
                BrandName = brands.FirstOrDefault(b => b.BrandId == brandId)?.Name,
                ImageUrl = request.ImageUrl,
            },
        });
    }
}
