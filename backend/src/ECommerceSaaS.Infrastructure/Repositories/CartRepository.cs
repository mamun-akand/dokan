using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class CartRepository : ICartRepository
{
    private readonly AppDbContext _db;

    public CartRepository(AppDbContext db) => _db = db;

    public Task<CartHeader?> GetActiveAsync(int accountId, int customerId, CancellationToken ct) =>
        (from c in _db.Carts.AsNoTracking()
         where c.AccountId == accountId && c.CustomerId == customerId && c.Status == CartStatus.Active
         orderby c.CartId descending
         select new CartHeader(c.CartId, c.CustomerId, c.BranchId, c.WarehouseId, c.CouponCode)).FirstOrDefaultAsync(ct);

    public async Task<int> CreateAsync(int accountId, int customerId, int branchId, int warehouseId, int actingUserId, CancellationToken ct)
    {
        var cart = new Cart
        {
            AccountId = accountId,
            BranchId = branchId,
            CustomerId = customerId,
            WarehouseId = warehouseId,
            Status = CartStatus.Active,
            CreatedBy = actingUserId,
        };

        _db.Carts.Add(cart);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return cart.CartId;
    }

    public Task MoveToBranchAsync(int accountId, int cartId, int branchId, int warehouseId, CancellationToken ct) =>
        (from c in _db.Carts where c.AccountId == accountId && c.CartId == cartId select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.BranchId, branchId).SetProperty(c => c.WarehouseId, warehouseId).SetProperty(c => c.UpdatedAt, DateTime.UtcNow), ct);

    public async Task<IReadOnlyList<CartLine>> GetLinesAsync(int accountId, int cartId, CancellationToken ct) =>
        await (from i in _db.CartItems.AsNoTracking()
               where i.AccountId == accountId && i.CartId == cartId
               orderby i.CartItemId
               select new CartLine(i.CartItemId, i.ItemId, i.VariantId, i.Quantity, i.AddedRate)).ToListAsync(ct);

    public async Task<int> AddLineAsync(int accountId, int cartId, int branchId, int itemId, int variantId, decimal quantity, decimal addedRate, int actingUserId, CancellationToken ct)
    {
        var line = new CartItem
        {
            CartId = cartId,
            AccountId = accountId,
            BranchId = branchId,
            ItemId = itemId,
            VariantId = variantId,
            Quantity = quantity,
            AddedRate = addedRate,
            CreatedBy = actingUserId,
        };

        _db.CartItems.Add(line);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return line.CartItemId;
    }

    public async Task<bool> SetQuantityAsync(int accountId, int cartId, int cartItemId, decimal quantity, int actingUserId, CancellationToken ct) =>
        await (from i in _db.CartItems where i.AccountId == accountId && i.CartId == cartId && i.CartItemId == cartItemId select i)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, quantity).SetProperty(i => i.UpdatedAt, DateTime.UtcNow).SetProperty(i => i.UpdatedBy, (int?)actingUserId), ct) > 0;

    public async Task<bool> RemoveLineAsync(int accountId, int cartId, int cartItemId, CancellationToken ct) =>
        await (from i in _db.CartItems where i.AccountId == accountId && i.CartId == cartId && i.CartItemId == cartItemId select i).ExecuteDeleteAsync(ct) > 0;

    public Task ClearAsync(int accountId, int cartId, CancellationToken ct) =>
        (from i in _db.CartItems where i.AccountId == accountId && i.CartId == cartId select i).ExecuteDeleteAsync(ct);

    public Task SetCouponAsync(int accountId, int cartId, string? code, CancellationToken ct) =>
        (from c in _db.Carts where c.AccountId == accountId && c.CartId == cartId select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.CouponCode, code).SetProperty(c => c.UpdatedAt, DateTime.UtcNow), ct);

    public Task MarkCheckedOutAsync(int accountId, int cartId, CancellationToken ct) =>
        (from c in _db.Carts where c.AccountId == accountId && c.CartId == cartId select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CartStatus.CheckedOut).SetProperty(c => c.UpdatedAt, DateTime.UtcNow), ct);
}

public sealed class CouponRepository : ICouponRepository
{
    private readonly AppDbContext _db;

    public CouponRepository(AppDbContext db) => _db = db;

    public Task<CouponRow?> GetByCodeAsync(int accountId, string code, CancellationToken ct) =>
        (from c in _db.Coupons.AsNoTracking()
         where c.AccountId == accountId && c.Code == code && !c.IsDeleted
         select new CouponRow(c.CouponId, c.BranchId, c.Code, c.Name, c.NameBn, c.DiscountType, c.DiscountValue, c.MaxDiscountAmount, c.MinOrderAmount, c.UsageLimit, c.PerCustomerLimit, c.UsedCount, c.StartsAt, c.EndsAt, c.IsActive)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CouponRow>> ListActiveAsync(int accountId, int branchId, DateTime nowUtc, CancellationToken ct) =>
        await (from c in _db.Coupons.AsNoTracking()
               where c.AccountId == accountId && !c.IsDeleted && c.IsActive && (c.BranchId == 0 || c.BranchId == branchId)
               where c.StartsAt == null || c.StartsAt <= nowUtc
               where c.EndsAt == null || c.EndsAt > nowUtc
               where c.UsageLimit == null || c.UsedCount < c.UsageLimit
               orderby c.CouponId descending
               select new CouponRow(c.CouponId, c.BranchId, c.Code, c.Name, c.NameBn, c.DiscountType, c.DiscountValue, c.MaxDiscountAmount, c.MinOrderAmount, c.UsageLimit, c.PerCustomerLimit, c.UsedCount, c.StartsAt, c.EndsAt, c.IsActive)).ToListAsync(ct);

    public Task<int> CountUsesByCustomerAsync(int accountId, int couponId, int customerId, CancellationToken ct) =>
        (from u in _db.CouponUsages.AsNoTracking()
         where u.AccountId == accountId && u.CouponId == couponId && u.CustomerId == customerId
         select u.UsageId).CountAsync(ct);

    public async Task<bool> TryConsumeAsync(int accountId, int couponId, CancellationToken ct) =>
        await (from c in _db.Coupons
               where c.AccountId == accountId && c.CouponId == couponId && !c.IsDeleted
               where c.UsageLimit == null || c.UsedCount < c.UsageLimit
               select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount + 1), ct) > 0;

    public async Task InsertUsageAsync(int accountId, int branchId, int couponId, int customerId, int orderHeaderId, decimal discountAmount, int actingUserId, CancellationToken ct)
    {
        _db.CouponUsages.Add(new CouponUsage
        {
            CouponId = couponId,
            AccountId = accountId,
            BranchId = branchId,
            CustomerId = customerId,
            OrderHeaderId = orderHeaderId,
            DiscountAmount = discountAmount,
            CreatedBy = actingUserId,
        });

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task<Shared.Models.PagedResult<Application.DTOs.Commerce.CouponResponse>> SearchAsync(int accountId, Shared.Models.PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var rows =
            from c in Coupons(accountId)
            where term == null || c.Code.Contains(term) || c.Name.Contains(term) || c.NameBn!.Contains(term)
            orderby c.CouponId descending
            select c;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return Shared.Models.PagedResult<Application.DTOs.Commerce.CouponResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public Task<Application.DTOs.Commerce.CouponResponse?> GetAsync(int accountId, int couponId, CancellationToken ct) =>
        Coupons(accountId).FirstOrDefaultAsync(c => c.CouponId == couponId, ct);

    public Task<bool> CodeExistsAsync(int accountId, string code, int? exceptCouponId, CancellationToken ct) =>
        (from c in _db.Coupons.AsNoTracking()
         where c.AccountId == accountId && c.Code == code && !c.IsDeleted && (exceptCouponId == null || c.CouponId != exceptCouponId)
         select c.CouponId).AnyAsync(ct);

    public async Task<int> InsertAsync(int accountId, CouponWrite write, int actingUserId, CancellationToken ct)
    {
        var coupon = new Coupon
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            Code = write.Code,
            Name = write.Name,
            NameBn = write.NameBn,
            DiscountType = write.DiscountType,
            DiscountValue = write.DiscountValue,
            MaxDiscountAmount = write.MaxDiscountAmount,
            MinOrderAmount = write.MinOrderAmount,
            UsageLimit = write.UsageLimit,
            PerCustomerLimit = write.PerCustomerLimit,
            StartsAt = write.StartsAt,
            EndsAt = write.EndsAt,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Coupons.Add(coupon);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return coupon.CouponId;
    }

    public async Task<bool> UpdateAsync(int accountId, int couponId, CouponWrite write, int actingUserId, CancellationToken ct) =>
        await (from c in _db.Coupons where c.AccountId == accountId && c.CouponId == couponId && !c.IsDeleted select c)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.BranchId, write.BranchId)
                .SetProperty(c => c.Code, write.Code)
                .SetProperty(c => c.Name, write.Name)
                .SetProperty(c => c.NameBn, write.NameBn)
                .SetProperty(c => c.DiscountType, write.DiscountType)
                .SetProperty(c => c.DiscountValue, write.DiscountValue)
                .SetProperty(c => c.MaxDiscountAmount, write.MaxDiscountAmount)
                .SetProperty(c => c.MinOrderAmount, write.MinOrderAmount)
                .SetProperty(c => c.UsageLimit, write.UsageLimit)
                .SetProperty(c => c.PerCustomerLimit, write.PerCustomerLimit)
                .SetProperty(c => c.StartsAt, write.StartsAt)
                .SetProperty(c => c.EndsAt, write.EndsAt)
                .SetProperty(c => c.IsActive, write.IsActive)
                .SetProperty(c => c.UpdatedAt, DateTime.UtcNow)
                .SetProperty(c => c.UpdatedBy, (int?)actingUserId), ct) > 0;

    public async Task<bool> DeleteAsync(int accountId, int couponId, int actingUserId, CancellationToken ct) =>
        await (from c in _db.Coupons where c.AccountId == accountId && c.CouponId == couponId && !c.IsDeleted select c)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsDeleted, true).SetProperty(c => c.IsActive, false).SetProperty(c => c.UpdatedAt, DateTime.UtcNow).SetProperty(c => c.UpdatedBy, (int?)actingUserId), ct) > 0;

    public async Task<IReadOnlyList<Application.DTOs.Commerce.PromotionResponse>> ListPromotionsAsync(int accountId, CancellationToken ct)
    {
        var promotions = await Promotions(accountId).OrderByDescending(p => p.PromotionId).ToListAsync(ct);
        var ids = promotions.Select(p => p.PromotionId).ToArray();

        var items = await (from pi in _db.PromotionItems.AsNoTracking()
                           where pi.AccountId == accountId && ids.Contains(pi.PromotionId)
                           select new { pi.PromotionId, pi.ItemId }).ToListAsync(ct);

        var byPromotion = items.ToLookup(i => i.PromotionId, i => i.ItemId);

        return promotions.Select(p => p with { ItemIds = byPromotion[p.PromotionId].ToList() }).ToList();
    }

    public async Task<Application.DTOs.Commerce.PromotionResponse?> GetPromotionAsync(int accountId, int promotionId, CancellationToken ct)
    {
        var promotion = await Promotions(accountId).FirstOrDefaultAsync(p => p.PromotionId == promotionId, ct);

        if (promotion is null)
        {
            return null;
        }

        var itemIds = await (from pi in _db.PromotionItems.AsNoTracking() where pi.AccountId == accountId && pi.PromotionId == promotionId select pi.ItemId).ToListAsync(ct);

        return promotion with { ItemIds = itemIds };
    }

    public async Task<int> InsertPromotionAsync(int accountId, PromotionWrite write, int actingUserId, CancellationToken ct)
    {
        var promotion = new Promotion
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            Name = write.Name,
            NameBn = write.NameBn,
            DiscountType = write.DiscountType,
            DiscountValue = write.DiscountValue,
            StartsAt = write.StartsAt,
            EndsAt = write.EndsAt,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Promotions.Add(promotion);
        await _db.SaveChangesAsync(ct);
        await ReplaceItemsAsync(accountId, promotion.PromotionId, write, actingUserId, ct);

        return promotion.PromotionId;
    }

    public async Task<bool> UpdatePromotionAsync(int accountId, int promotionId, PromotionWrite write, int actingUserId, CancellationToken ct)
    {
        var updated = await (from p in _db.Promotions where p.AccountId == accountId && p.PromotionId == promotionId && !p.IsDeleted select p)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.BranchId, write.BranchId)
                .SetProperty(p => p.Name, write.Name)
                .SetProperty(p => p.NameBn, write.NameBn)
                .SetProperty(p => p.DiscountType, write.DiscountType)
                .SetProperty(p => p.DiscountValue, write.DiscountValue)
                .SetProperty(p => p.StartsAt, write.StartsAt)
                .SetProperty(p => p.EndsAt, write.EndsAt)
                .SetProperty(p => p.IsActive, write.IsActive)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow)
                .SetProperty(p => p.UpdatedBy, (int?)actingUserId), ct) > 0;

        if (updated)
        {
            await ReplaceItemsAsync(accountId, promotionId, write, actingUserId, ct);
        }

        return updated;
    }

    public async Task<bool> DeletePromotionAsync(int accountId, int promotionId, int actingUserId, CancellationToken ct) =>
        await (from p in _db.Promotions where p.AccountId == accountId && p.PromotionId == promotionId && !p.IsDeleted select p)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsDeleted, true).SetProperty(p => p.IsActive, false).SetProperty(p => p.UpdatedAt, DateTime.UtcNow).SetProperty(p => p.UpdatedBy, (int?)actingUserId), ct) > 0;

    private async Task ReplaceItemsAsync(int accountId, int promotionId, PromotionWrite write, int actingUserId, CancellationToken ct)
    {
        await (from pi in _db.PromotionItems where pi.AccountId == accountId && pi.PromotionId == promotionId select pi).ExecuteDeleteAsync(ct);

        _db.PromotionItems.AddRange(write.ItemIds.Select(itemId => new PromotionItem
        {
            PromotionId = promotionId,
            AccountId = accountId,
            BranchId = write.BranchId,
            ItemId = itemId,
            CreatedBy = actingUserId,
        }));

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    private IQueryable<Application.DTOs.Commerce.CouponResponse> Coupons(int accountId) =>
        from c in _db.Coupons.AsNoTracking()
        where c.AccountId == accountId && !c.IsDeleted
        select new Application.DTOs.Commerce.CouponResponse
        {
            CouponId = c.CouponId,
            BranchId = c.BranchId,
            Code = c.Code,
            Name = c.Name,
            NameBn = c.NameBn,
            DiscountType = c.DiscountType,
            DiscountValue = c.DiscountValue,
            MaxDiscountAmount = c.MaxDiscountAmount,
            MinOrderAmount = c.MinOrderAmount,
            UsageLimit = c.UsageLimit,
            PerCustomerLimit = c.PerCustomerLimit,
            UsedCount = c.UsedCount,
            StartsAt = c.StartsAt,
            EndsAt = c.EndsAt,
            IsActive = c.IsActive,
        };

    private IQueryable<Application.DTOs.Commerce.PromotionResponse> Promotions(int accountId) =>
        from p in _db.Promotions.AsNoTracking()
        where p.AccountId == accountId && !p.IsDeleted
        select new Application.DTOs.Commerce.PromotionResponse
        {
            PromotionId = p.PromotionId,
            BranchId = p.BranchId,
            Name = p.Name,
            NameBn = p.NameBn,
            DiscountType = p.DiscountType,
            DiscountValue = p.DiscountValue,
            StartsAt = p.StartsAt,
            EndsAt = p.EndsAt,
            IsActive = p.IsActive,
        };
}
