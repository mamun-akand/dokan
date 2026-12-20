using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class ItemScanRepository : IItemScanRepository
{
    private readonly AppDbContext _db;

    public ItemScanRepository(AppDbContext db) => _db = db;

    public async Task<ScanItem?> FindItemAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && !i.IsDeleted
            where spellings.Contains(i.Barcode!)
                  || (from v in _db.ItemVariants.AsNoTracking()
                      where v.AccountId == accountId && v.ItemId == i.ItemId && !v.IsDeleted && spellings.Contains(v.Barcode!)
                      select v.VariantId).Any()
            orderby i.IsActive descending, i.ItemId
            select new ScanItem
            {
                ItemId = i.ItemId,
                Name = i.Name,
                NameBn = i.NameBn,
                Code = i.Code,
                BrandName = (from b in _db.Brands where b.BrandId == i.BrandId select b.Name).FirstOrDefault(),
                PrimaryImageUrl = i.PrimaryImageUrl,
                IsActive = i.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<ReferenceRow>> FindReferenceAsync(string barcodeKey, CancellationToken ct)
    {
        var query =
            from r in _db.ItemReferences.AsNoTracking()
            where r.BarcodeKey == barcodeKey
            select new ReferenceRow
            {
                ItemName = r.ItemName,
                Source = r.Source,
                PrintedItemCode = r.PrintedItemCode,
                CategoryName = r.CategoryName,
                SubCategoryName = r.SubCategoryName,
                MinorCategoryName = r.MinorCategoryName,
                Mrp = r.Mrp,
                IsActive = r.IsActive,
                SourceUpdatedAt = r.SourceUpdatedAt,
                AiNameEn = r.AiNameEn,
                AiNameBn = r.AiNameBn,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ScanItem>> ListItemsWithBarcodeAsync(int accountId, IReadOnlyList<string> spellings, int? exceptItemId, CancellationToken ct)
    {
        var except = exceptItemId ?? 0;
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && !i.IsDeleted && i.ItemId != except
            where spellings.Contains(i.Barcode!)
                  || (from v in _db.ItemVariants.AsNoTracking()
                      where v.AccountId == accountId && v.ItemId == i.ItemId && !v.IsDeleted && spellings.Contains(v.Barcode!)
                      select v.VariantId).Any()
            orderby i.ItemId
            select new ScanItem
            {
                ItemId = i.ItemId,
                Name = i.Name,
                NameBn = i.NameBn,
                Code = i.Code,
                PrimaryImageUrl = i.PrimaryImageUrl,
                IsActive = i.IsActive,
            };

        return await query.Take(5).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ShopItemName>> ListOtherShopsItemsAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId != accountId && !i.IsDeleted
            where spellings.Contains(i.Barcode!)
            join b in _db.Brands.AsNoTracking() on i.BrandId equals b.BrandId into brand
            from b in brand.DefaultIfEmpty()
            select new ShopItemName(i.Name, b == null ? null : b.Name);

        return await query.Take(20).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ScanItem>> ListItemsWithoutBarcodeAsync(int accountId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && !i.IsDeleted
            // No barcode yet - or one that cannot be a product's: a QR code's web address saved by mistake,
            // letters, a wrong length. Those items are waiting for their real barcode too.
            where i.Barcode == null || i.Barcode == ""
                  || EF.Functions.Like(i.Barcode, "%[^0-9]%")
                  || (i.Barcode.Length != 8 && i.Barcode.Length != 12 && i.Barcode.Length != 13 && i.Barcode.Length != 14)
            where !_db.ItemVariants.Any(v => v.ItemId == i.ItemId && !v.IsDeleted && v.Barcode != null && v.Barcode != "")
            join b in _db.Brands.AsNoTracking() on i.BrandId equals b.BrandId into brand
            from b in brand.DefaultIfEmpty()
            select new ScanItem
            {
                ItemId = i.ItemId,
                Name = i.Name,
                NameBn = i.NameBn,
                Code = i.Code,
                BrandName = b == null ? null : b.Name,
                PrimaryImageUrl = i.PrimaryImageUrl,
                IsActive = i.IsActive,
            };

        return await query.ToListAsync(ct);
    }
}
