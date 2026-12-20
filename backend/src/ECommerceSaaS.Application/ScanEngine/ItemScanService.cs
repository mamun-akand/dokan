using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Scan to add: is the pack already ours, is it one of our items that has no barcode yet, or is it new -
/// and if new, what does the reference list say it is. Read-only: saving goes through the normal item
/// endpoints (set barcode, create item), so this engine can be switched off without touching them.
/// </summary>
public sealed class ItemScanService : IItemScanService
{
    private readonly IItemScanRepository _scan;
    private readonly ICategoryRepository _categories;
    private readonly IBrandRepository _brands;
    private readonly IUnitRepository _units;
    private readonly ProductEvidence _evidence;

    public ItemScanService(IItemScanRepository scan, ICategoryRepository categories, IBrandRepository brands, IUnitRepository units, ProductEvidence evidence)
    {
        _scan = scan;
        _evidence = evidence;
        _categories = categories;
        _brands = brands;
        _units = units;
    }

    public async Task<ItemScanResponse> ScanAsync(TenantContext tenant, string code, CancellationToken ct)
    {
        var typed = (code ?? string.Empty).Trim();
        var key = BarcodeKey.Normalise(typed);
        var isRealBarcode = key is not null && BarcodeKey.HasValidCheckDigit(key);
        var barcode = isRealBarcode ? key! : typed;

        // 1. Ours already.
        var mine = await _scan.FindItemAsync(tenant.AccountId, BarcodeKey.Spellings(typed), ct);

        if (mine is not null)
        {
            return new ItemScanResponse { Status = ScanStatus.Exists, Barcode = barcode, Item = mine };
        }

        // 2. Known to the reference list? Only real, shared barcodes - a shop's own codes mean nothing elsewhere.
        if (!isRealBarcode || BarcodeKey.IsStoreOnly(key!))
        {
            return new ItemScanResponse { Status = ScanStatus.Unknown, Barcode = barcode };
        }

        var rows = await _scan.FindReferenceAsync(key!, ct);

        // 3. Every other source beside it: other Dokan shops, the free product databases - asked now (a few
        // seconds at most, and only the first time anyone scans the pack; after that from the cache), so the
        // editor opens with the best the sources agree on rather than the reference list's word alone.
        var evidence = await _evidence.GatherAsync(tenant.AccountId, key!, rows, askOutside: true, ct);

        if (evidence.Count == 0)
        {
            return new ItemScanResponse { Status = ScanStatus.Unknown, Barcode = barcode };
        }

        var brands = await _brands.ListAsync(tenant.AccountId, true, ct);
        var check = ProductVerifier.Verify(new VerifyInput { Typed = barcode, Evidence = evidence, Brands = brands });

        // Sources that answered without a usable name: as good as nobody knowing it.
        if (check.Suggested is not { } suggested)
        {
            return new ItemScanResponse { Status = ScanStatus.Unknown, Barcode = barcode };
        }

        // Only the list's rows that name the agreed product are used. The list outvoted by the other sources
        // (it has mistakes now and then) gives nothing - not its name, nor its shelf, nor its MRP, which belong
        // to another product; one shop's wrong row among several right ones is simply left out.
        var doubtful = check.Findings.Any(f => f.Code == CheckCodes.ReferenceDoubtful);
        var agreeing = (from r in rows where ProductVerifier.SameProduct(r.ItemName, suggested.Name) select r).ToList();
        IReadOnlyList<ReferenceRow> listRows = agreeing.Count > 0 ? agreeing : doubtful ? [] : rows;
        var useList = listRows.Count > 0;

        // The list's row when it stands (its shelves and MRP fill the draft); otherwise the agreed sources' pack.
        var best = useList
            ? (from r in listRows orderby r.IsActive descending, r.SourceUpdatedAt descending select r).First()
            : new ReferenceRow { ItemName = suggested.Name, MinorCategoryName = suggested.CategoryName, IsActive = true };
        var name = ProductName.Parse(suggested.Name);

        // The list's MRP is for the list's pack size; when the sources agree on another size it is not this pack's.
        var listName = ProductName.Parse(best.ItemName);
        if (listName.Size is not null && name.Size is not null && !ProductVerifier.SameSize(listName, name))
        {
            best = best with { Mrp = null };
        }

        var others = (from r in rows
                      where r.ItemName != best.ItemName
                      select r.ItemName).Distinct().ToList();

        var reference = new ScanReference
        {
            Name = best.ItemName,
            Source = useList ? ProductSources.Reference : check.Sources.First(s => s.Agrees).Source,
            Size = name.Size,
            CategoryName = best.CategoryName,
            SubCategoryName = best.SubCategoryName,
            MinorCategoryName = best.MinorCategoryName,
            Mrp = best.Mrp,
            OtherNames = others,
        };

        var draft = await DraftAsync(tenant, best, name, barcode, brands, ct);

        // The agreed name is the list's own spelling when the list agrees, with the size put in when only another
        // source knew it. The list's Bangla name goes with the list's name only.
        draft = draft with
        {
            Name = suggested.Name,
            NameBn = useList && string.Equals(suggested.Name, draft.Name, StringComparison.OrdinalIgnoreCase) ? draft.NameBn : null,
            BrandId = draft.BrandId ?? suggested.BrandId,
            ImageUrl = suggested.ImageUrl,
        };

        // 4. One of our items that has no barcode yet (or only a broken one)? Checked against every name the
        // sources agree on - each supplier code's, the cleaned-up English one, the other shops' and databases' -
        // so a pack filed twice, or spelled oddly in one place, still finds the shop's item. An outvoted list row
        // is left out: it names another product. Staff confirm the pick.
        var referenceNames =
            (from r in listRows select r.ItemName)
            .Concat(from r in listRows where !string.IsNullOrWhiteSpace(r.AiNameEn) select r.AiNameEn!)
            .Concat(from s in check.Sources where s.Agrees select s.Name)
            .Append(suggested.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(ProductName.Parse)
            .ToList();
        IReadOnlyList<ScanCandidate> candidates = NameMatcher.Rank(referenceNames, await _scan.ListItemsWithoutBarcodeAsync(tenant.AccountId, ct));

        return new ItemScanResponse
        {
            Status = candidates.Count > 0 ? ScanStatus.Match : ScanStatus.Reference,
            Barcode = barcode,
            Reference = reference,
            Candidates = candidates,
            Draft = draft,
            Check = check,
        };
    }

    // 5. A new item filled in as far as the reference allows; staff check it before saving.
    private async Task<ItemDraft> DraftAsync(TenantContext tenant, ReferenceRow row, ProductName name, string barcode, IReadOnlyList<BrandResponse> brands, CancellationToken ct)
    {
        var categories = await _categories.ListAsync(tenant.AccountId, true, ct);
        var units = await _units.ListAsync(tenant.AccountId, true, ct);
        var mrp = row.Mrp ?? 0;

        return new ItemDraft
        {
            Name = string.IsNullOrWhiteSpace(row.AiNameEn) ? ProductName.Tidy(row.ItemName) : row.AiNameEn,
            NameBn = row.AiNameBn,
            CategoryId = SuggestCategory(row, name, categories),
            BrandId = SuggestBrand(name, brands),
            UnitId = SuggestUnit(name, units),
            Mrp = mrp,
            SellingPrice = mrp,
            Barcode = barcode,
        };
    }

    /// <summary>The leaf category whose name shares most words with the source's own shelf names,
    /// the minor (most specific) one counting double, then the product name.</summary>
    private static int? SuggestCategory(ReferenceRow row, ProductName name, IReadOnlyList<CategoryResponse> categories)
    {
        var minor = ProductName.Parse(row.MinorCategoryName).Words;
        var sub = ProductName.Parse(row.SubCategoryName).Words;

        var ranked =
            from c in categories
            where c.ParentCategoryId != 0
            let words = ProductName.Parse(c.Name).Words
            let score = 2 * words.Count(minor.Contains) + words.Count(sub.Contains) + words.Count(name.Words.Contains)
            where score > 0
            orderby score descending, c.SortOrder
            select c.CategoryId;

        return ranked.Cast<int?>().FirstOrDefault();
    }

    /// <summary>The longest brand name the product name starts with: "ACI Pure Salt" is ACI Pure before ACI.</summary>
    private static int? SuggestBrand(ProductName name, IReadOnlyList<BrandResponse> brands)
    {
        var ranked =
            from b in brands
            let words = ProductName.Parse(b.Name).Words
            where words.Count > 0 && words.Count <= name.Words.Count && words.SequenceEqual(name.Words.Take(words.Count))
            orderby words.Count descending
            select b.BrandId;

        return ranked.Cast<int?>().FirstOrDefault();
    }

    /// <summary>Packs by weight are packets, by volume bottles, the rest pieces - a starting point to change.</summary>
    private static int? SuggestUnit(ProductName name, IReadOnlyList<UnitResponse> units)
    {
        var shortName = name.Size switch
        {
            string s when s.EndsWith('g') => "pkt",
            string s when s.EndsWith("ml") => "btl",
            _ => "pc",
        };

        var match = from u in units
                    where string.Equals(u.ShortName, shortName, StringComparison.OrdinalIgnoreCase)
                    select u.UnitId;

        return match.Cast<int?>().FirstOrDefault();
    }
}
