namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Everything anybody says about a barcode, as claims for <see cref="ProductVerifier"/>: the reference list,
/// the items other Dokan shops saved with it (staff held the pack), and the free
/// product databases.
/// </summary>
public sealed class ProductEvidence
{
    private readonly IItemScanRepository _scan;
    private readonly IProductSourceLookup _lookup;

    public ProductEvidence(IItemScanRepository scan, IProductSourceLookup lookup)
    {
        _scan = scan;
        _lookup = lookup;
    }

    /// <param name="rows">The reference list's rows for the barcode, when the caller has them already.</param>
    /// <param name="askOutside">False keeps it instant: outside databases only as far as cached.</param>
    public async Task<IReadOnlyList<Evidence>> GatherAsync(int accountId, string barcodeKey, IReadOnlyList<ReferenceRow>? rows, bool askOutside, CancellationToken ct)
    {
        rows ??= await _scan.FindReferenceAsync(barcodeKey, ct);
        var shops = await _scan.ListOtherShopsItemsAsync(accountId, BarcodeKey.Spellings(barcodeKey), ct);
        var outside = await _lookup.LookupAsync(barcodeKey, askOutside, ct);

        // The list holds several shops' lists (Shwapno, other iPOS shops): each more shop with the same name
        // counts for more, up to a point - the same rule as Dokan's own shops below.
        var fromReference =
            from r in rows
            group r by r.ItemName.Trim().ToLowerInvariant() into g
            let best = (from r in g orderby r.IsActive descending, r.SourceUpdatedAt descending select r).First()
            let lists = (from r in g select r.Source).Distinct().Count()
            select new Evidence
            {
                Source = ProductSources.Reference,
                Name = best.ItemName,
                DisplayName = string.IsNullOrWhiteSpace(best.AiNameEn) ? ProductName.Tidy(best.ItemName) : best.AiNameEn,
                Category = best.MinorCategoryName ?? best.SubCategoryName,
                Weight = Math.Min((best.IsActive ? 2 : 1.5) + lists - 1, 4),
            };

        // One shop weighs as much as the reference list (its item may carry a misread barcode); several shops
        // saving the same name count for more, up to a point.
        var fromShops =
            from s in shops
            group s by s.Name.Trim().ToLowerInvariant() into g
            select new Evidence
            {
                Source = ProductSources.Shops,
                Name = g.First().Name.Trim(),
                DisplayName = g.First().Name.Trim(),
                Brand = g.Select(s => s.BrandName).FirstOrDefault(b => !string.IsNullOrWhiteSpace(b)),
                Weight = Math.Min(2 + g.Count() - 1, 4),
            };

        var fromOutside =
            from o in outside
            where !string.IsNullOrWhiteSpace(o.Name)
            select new Evidence
            {
                Source = o.Source,
                Name = o.Name!,
                Brand = o.Brand,
                Quantity = o.Quantity,
                Category = o.Category,
                ImageUrl = o.ImageUrl,
                // UPCitemdb now and then answers with an unrelated product (a bulb for tomato paste), and a name
                // in another language ("Papier Aluminium") reads as another product: either may confirm, never
                // contest the others on its own.
                Weight = o.Source == ProductSources.UpcItemDb || o.NameLanguage is { } language && language != "en" ? 1 : 2,
            };

        return fromShops.Concat(fromReference).Concat(fromOutside).ToList();
    }
}
