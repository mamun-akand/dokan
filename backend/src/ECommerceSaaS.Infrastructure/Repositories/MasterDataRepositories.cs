using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;


public sealed class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public CategoryRepository(AppDbContext db) => _db = db;


    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct)
    {
        var query =
            from c in _db.Categories.AsNoTracking()
            from s in _db.AccountCategories.AsNoTracking()
                .Where(s => s.AccountId == accountId && s.CategoryId == c.CategoryId)
                .DefaultIfEmpty()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && !c.IsDeleted
            where !activeOnly || (c.IsActive && (s == null || s.IsActive))
            orderby c.ParentCategoryId, c.SortOrder, c.Name
            select new CategoryResponse
            {
                CategoryId = c.CategoryId,
                ParentCategoryId = c.ParentCategoryId,
                Name = c.Name,
                NameBn = c.NameBn,
                Slug = c.Slug,
                Description = c.Description,
                DescriptionBn = c.DescriptionBn,
                ImageUrl = c.ImageUrl,
                SortOrder = c.SortOrder,
                IsActive = c.IsActive && (s == null || s.IsActive),
                IsShared = c.AccountId == Accounts.Shared,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<CategoryResponse?> GetAsync(int accountId, int categoryId, CancellationToken ct)
    {
        var query =
            from c in _db.Categories.AsNoTracking()
            from s in _db.AccountCategories.AsNoTracking()
                .Where(s => s.AccountId == accountId && s.CategoryId == c.CategoryId)
                .DefaultIfEmpty()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && c.CategoryId == categoryId && !c.IsDeleted
            select new CategoryResponse
            {
                CategoryId = c.CategoryId,
                ParentCategoryId = c.ParentCategoryId,
                Name = c.Name,
                NameBn = c.NameBn,
                Slug = c.Slug,
                Description = c.Description,
                DescriptionBn = c.DescriptionBn,
                ImageUrl = c.ImageUrl,
                SortOrder = c.SortOrder,
                IsActive = c.IsActive && (s == null || s.IsActive),
                IsShared = c.AccountId == Accounts.Shared,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> SlugExistsAsync(int accountId, string slug, int? excludeCategoryId, CancellationToken ct)
    {
        var query =
            from c in _db.Categories.AsNoTracking()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && c.Slug == slug && !c.IsDeleted
            where excludeCategoryId == null || c.CategoryId != excludeCategoryId
            select c.CategoryId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> ExistsAsync(int accountId, int categoryId, CancellationToken ct)
    {
        var query =
            from c in _db.Categories.AsNoTracking()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && c.CategoryId == categoryId && !c.IsDeleted
            select c.CategoryId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CountChildrenAsync(int accountId, int categoryId, CancellationToken ct)
    {
        var query =
            from c in _db.Categories.AsNoTracking()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && c.ParentCategoryId == categoryId && !c.IsDeleted
            select c.CategoryId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CountItemsAsync(int accountId, int categoryId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && i.CategoryId == categoryId && !i.IsDeleted
            select i.ItemId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CountItemsInAsync(int accountId, IReadOnlyCollection<int> categoryIds, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && categoryIds.Contains(i.CategoryId) && !i.IsDeleted
            select i.ItemId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, CategoryWrite write, int actingUserId, CancellationToken ct)
    {
        var category = new Category
        {
            AccountId = accountId,
            BranchId = 0,
            ParentCategoryId = write.ParentCategoryId,
            Name = write.Name,
            NameBn = write.NameBn,
            Slug = write.Slug,
            Description = write.Description,
            DescriptionBn = write.DescriptionBn,
            ImageUrl = write.ImageUrl,
            SortOrder = write.SortOrder,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return category.CategoryId;
    }

    public async Task<bool> UpdateAsync(int accountId, int categoryId, CategoryWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from c in _db.Categories
            where c.AccountId == accountId && c.CategoryId == categoryId && !c.IsDeleted
            select c;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(c => c.ParentCategoryId, write.ParentCategoryId)
                .SetProperty(c => c.Name, write.Name)
                .SetProperty(c => c.NameBn, write.NameBn)
                .SetProperty(c => c.Slug, write.Slug)
                .SetProperty(c => c.Description, write.Description)
                .SetProperty(c => c.DescriptionBn, write.DescriptionBn)
                .SetProperty(c => c.ImageUrl, write.ImageUrl)
                .SetProperty(c => c.SortOrder, write.SortOrder)
                .SetProperty(c => c.IsActive, write.IsActive)
                .SetProperty(c => c.UpdatedAt, now)
                .SetProperty(c => c.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task SetActiveAsync(int accountId, int categoryId, bool isShared, bool isActive, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        if (!isShared)
        {
            var own =
                from c in _db.Categories
                where c.AccountId == accountId && c.CategoryId == categoryId && !c.IsDeleted
                select c;

            await own.ExecuteUpdateAsync(
                s => s
                    .SetProperty(c => c.IsActive, isActive)
                    .SetProperty(c => c.UpdatedAt, now)
                    .SetProperty(c => c.UpdatedBy, (int?)actingUserId),
                ct);

            return;
        }

        var existing =
            from s in _db.AccountCategories
            where s.AccountId == accountId && s.CategoryId == categoryId
            select s;

        var affected = await existing.ExecuteUpdateAsync(
            s => s
                .SetProperty(x => x.IsActive, isActive)
                .SetProperty(x => x.UpdatedAt, now)
                .SetProperty(x => x.UpdatedBy, actingUserId),
            ct);

        if (affected == 0)
        {
            _db.AccountCategories.Add(new AccountCategory
            {
                AccountId = accountId,
                CategoryId = categoryId,
                IsActive = isActive,
                UpdatedAt = now,
                UpdatedBy = actingUserId,
            });
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int categoryId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from c in _db.Categories
            where c.AccountId == accountId && c.CategoryId == categoryId && !c.IsDeleted
            select c;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(c => c.IsDeleted, true)
                .SetProperty(c => c.IsActive, false)
                .SetProperty(c => c.UpdatedAt, now)
                .SetProperty(c => c.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}

public sealed class BrandRepository : IBrandRepository
{
    private readonly AppDbContext _db;

    public BrandRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<BrandResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct)
    {
        var query =
            from b in _db.Brands.AsNoTracking()
            where (b.AccountId == accountId || b.AccountId == Accounts.Shared) && !b.IsDeleted
            where !activeOnly || b.IsActive
            orderby b.Name
            select new BrandResponse
            {
                BrandId = b.BrandId,
                Name = b.Name,
                NameBn = b.NameBn,
                Slug = b.Slug,
                Description = b.Description,
                LogoUrl = b.LogoUrl,
                IsActive = b.IsActive,
                IsShared = b.AccountId == Accounts.Shared,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<BrandResponse?> GetAsync(int accountId, int brandId, CancellationToken ct)
    {
        var query =
            from b in _db.Brands.AsNoTracking()
            where (b.AccountId == accountId || b.AccountId == Accounts.Shared) && b.BrandId == brandId && !b.IsDeleted
            select new BrandResponse
            {
                BrandId = b.BrandId,
                Name = b.Name,
                NameBn = b.NameBn,
                Slug = b.Slug,
                Description = b.Description,
                LogoUrl = b.LogoUrl,
                IsActive = b.IsActive,
                IsShared = b.AccountId == Accounts.Shared,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> SlugExistsAsync(int accountId, string slug, int? excludeBrandId, CancellationToken ct)
    {
        var query =
            from b in _db.Brands.AsNoTracking()
            where (b.AccountId == accountId || b.AccountId == Accounts.Shared) && b.Slug == slug && !b.IsDeleted
            where excludeBrandId == null || b.BrandId != excludeBrandId
            select b.BrandId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> ExistsAsync(int accountId, int brandId, CancellationToken ct)
    {
        var query =
            from b in _db.Brands.AsNoTracking()
            where (b.AccountId == accountId || b.AccountId == Accounts.Shared) && b.BrandId == brandId && !b.IsDeleted
            select b.BrandId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CountItemsAsync(int accountId, int brandId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && i.BrandId == brandId && !i.IsDeleted
            select i.ItemId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, BrandWrite write, int actingUserId, CancellationToken ct)
    {
        var brand = new Brand
        {
            AccountId = accountId,
            BranchId = 0,
            Name = write.Name,
            NameBn = write.NameBn,
            Slug = write.Slug,
            Description = write.Description,
            LogoUrl = write.LogoUrl,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Brands.Add(brand);
        await _db.SaveChangesAsync(ct);

        return brand.BrandId;
    }

    public async Task<bool> UpdateAsync(int accountId, int brandId, BrandWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Brands
            where b.AccountId == accountId && b.BrandId == brandId && !b.IsDeleted
            select b;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.Name, write.Name)
                .SetProperty(b => b.NameBn, write.NameBn)
                .SetProperty(b => b.Slug, write.Slug)
                .SetProperty(b => b.Description, write.Description)
                .SetProperty(b => b.LogoUrl, write.LogoUrl)
                .SetProperty(b => b.IsActive, write.IsActive)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int brandId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from b in _db.Brands
            where b.AccountId == accountId && b.BrandId == brandId && !b.IsDeleted
            select b;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(b => b.IsDeleted, true)
                .SetProperty(b => b.IsActive, false)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}

public sealed class UnitRepository : IUnitRepository
{
    private readonly AppDbContext _db;

    public UnitRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<UnitResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct)
    {
        var query =
            from u in _db.Units.AsNoTracking()
            where (u.AccountId == accountId || u.AccountId == Accounts.Shared) && !u.IsDeleted
            where !activeOnly || u.IsActive
            orderby u.Name
            select new UnitResponse
            {
                UnitId = u.UnitId,
                Name = u.Name,
                NameBn = u.NameBn,
                ShortName = u.ShortName,
                ShortNameBn = u.ShortNameBn,
                DecimalPlaces = u.DecimalPlaces,
                IsActive = u.IsActive,
                IsShared = u.AccountId == Accounts.Shared,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<UnitResponse?> GetAsync(int accountId, int unitId, CancellationToken ct)
    {
        var query =
            from u in _db.Units.AsNoTracking()
            where (u.AccountId == accountId || u.AccountId == Accounts.Shared) && u.UnitId == unitId && !u.IsDeleted
            select new UnitResponse
            {
                UnitId = u.UnitId,
                Name = u.Name,
                NameBn = u.NameBn,
                ShortName = u.ShortName,
                ShortNameBn = u.ShortNameBn,
                DecimalPlaces = u.DecimalPlaces,
                IsActive = u.IsActive,
                IsShared = u.AccountId == Accounts.Shared,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> ShortNameExistsAsync(int accountId, string shortName, int? excludeUnitId, CancellationToken ct)
    {
        var query =
            from u in _db.Units.AsNoTracking()
            where (u.AccountId == accountId || u.AccountId == Accounts.Shared) && u.ShortName == shortName && !u.IsDeleted
            where excludeUnitId == null || u.UnitId != excludeUnitId
            select u.UnitId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> ExistsAsync(int accountId, int unitId, CancellationToken ct)
    {
        var query =
            from u in _db.Units.AsNoTracking()
            where (u.AccountId == accountId || u.AccountId == Accounts.Shared) && u.UnitId == unitId && !u.IsDeleted
            select u.UnitId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CountItemsAsync(int accountId, int unitId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && i.UnitId == unitId && !i.IsDeleted
            select i.ItemId;

        return await query.CountAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, UnitWrite write, int actingUserId, CancellationToken ct)
    {
        var unit = new Unit
        {
            AccountId = accountId,
            BranchId = 0,
            Name = write.Name,
            NameBn = write.NameBn,
            ShortName = write.ShortName,
            ShortNameBn = write.ShortNameBn,
            DecimalPlaces = write.DecimalPlaces,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Units.Add(unit);
        await _db.SaveChangesAsync(ct);

        return unit.UnitId;
    }

    public async Task<bool> UpdateAsync(int accountId, int unitId, UnitWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from u in _db.Units
            where u.AccountId == accountId && u.UnitId == unitId && !u.IsDeleted
            select u;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.Name, write.Name)
                .SetProperty(u => u.NameBn, write.NameBn)
                .SetProperty(u => u.ShortName, write.ShortName)
                .SetProperty(u => u.ShortNameBn, write.ShortNameBn)
                .SetProperty(u => u.DecimalPlaces, write.DecimalPlaces)
                .SetProperty(u => u.IsActive, write.IsActive)
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int unitId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from u in _db.Units
            where u.AccountId == accountId && u.UnitId == unitId && !u.IsDeleted
            select u;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(u => u.IsDeleted, true)
                .SetProperty(u => u.IsActive, false)
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}
