using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed record CouponEvaluation(CouponRow? Coupon, decimal Discount, string? Message);

public sealed class CouponService : ICouponService
{
    private readonly ICouponRepository _coupons;
    private readonly ICatalogLookupRepository _catalog;
    private readonly TimeProvider _clock;

    public CouponService(ICouponRepository coupons, ICatalogLookupRepository catalog, TimeProvider clock)
    {
        _coupons = coupons;
        _catalog = catalog;
        _clock = clock;
    }

    public async Task<CouponEvaluation> EvaluateAsync(TenantContext tenant, string? code, decimal orderAmount, int customerId, CancellationToken ct)
    {
        var trimmed = code?.Trim().ToUpperInvariant();

        if (string.IsNullOrEmpty(trimmed))
        {
            return new CouponEvaluation(null, 0m, null);
        }

        var coupon = await _coupons.GetByCodeAsync(tenant.AccountId, trimmed, ct);
        var now = _clock.GetUtcNow().UtcDateTime;

        if (coupon is null || !coupon.IsActive)
        {
            return new CouponEvaluation(null, 0m, "This code is not valid");
        }

        if (coupon.StartsAt is { } starts && starts > now)
        {
            return new CouponEvaluation(null, 0m, "This code is not active yet");
        }

        if (coupon.EndsAt is { } ends && ends <= now)
        {
            return new CouponEvaluation(null, 0m, "This code has expired");
        }

        if (coupon.BranchId > 0 && coupon.BranchId != tenant.BranchId)
        {
            return new CouponEvaluation(null, 0m, "This code is for another branch");
        }

        if (orderAmount < coupon.MinOrderAmount)
        {
            return new CouponEvaluation(null, 0m, $"Add {Money.Round(coupon.MinOrderAmount - orderAmount)} more to use this code");
        }

        if (coupon.UsageLimit is { } limit && coupon.UsedCount >= limit)
        {
            return new CouponEvaluation(null, 0m, "This code has been fully used");
        }

        if (coupon.PerCustomerLimit is { } perCustomer && await _coupons.CountUsesByCustomerAsync(tenant.AccountId, coupon.CouponId, customerId, ct) >= perCustomer)
        {
            return new CouponEvaluation(null, 0m, "You have already used this code");
        }

        var discount = Money.Discount(coupon.DiscountType, coupon.DiscountValue, orderAmount, coupon.MaxDiscountAmount);

        return new CouponEvaluation(coupon, discount, null);
    }

    public async Task<IReadOnlyList<OfferBanner>> ActiveOffersAsync(TenantContext tenant, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var banners = new List<OfferBanner>();

        foreach (var c in await _coupons.ListActiveAsync(tenant.AccountId, tenant.BranchId, now, ct))
        {
            var off = c.DiscountType == DiscountType.Percent ? $"{Trim(c.DiscountValue)}% off" : $"৳{Trim(c.DiscountValue)} off";
            var offBn = c.DiscountType == DiscountType.Percent ? $"{Bn(Trim(c.DiscountValue))}% ছাড়" : $"৳{Bn(Trim(c.DiscountValue))} ছাড়";
            var min = c.MinOrderAmount > 0 ? $" on orders over ৳{Trim(c.MinOrderAmount)}" : string.Empty;
            var minBn = c.MinOrderAmount > 0 ? $" ৳{Bn(Trim(c.MinOrderAmount))}-এর বেশি অর্ডারে" : string.Empty;

            banners.Add(new OfferBanner
            {
                Kind = "coupon",
                Title = off,
                TitleBn = offBn,
                Subtitle = $"{c.Name}{min}. Use code {c.Code} at checkout.",
                SubtitleBn = $"{c.NameBn ?? c.Name}{minBn}। চেকআউটে {c.Code} কোড দিন।",
                Code = c.Code,
                EndsAt = c.EndsAt,
            });
        }

        foreach (var p in await _coupons.ListPromotionsAsync(tenant.AccountId, ct))
        {
            if (!p.IsActive || (p.BranchId != 0 && p.BranchId != tenant.BranchId)) continue;
            if (p.StartsAt is { } s && s > now) continue;
            if (p.EndsAt is { } e && e <= now) continue;

            var off = p.DiscountType == DiscountType.Percent ? $"{Trim(p.DiscountValue)}% off" : $"৳{Trim(p.DiscountValue)} off";
            var offBn = p.DiscountType == DiscountType.Percent ? $"{Bn(Trim(p.DiscountValue))}% ছাড়" : $"৳{Bn(Trim(p.DiscountValue))} ছাড়";

            banners.Add(new OfferBanner
            {
                Kind = "promotion",
                Title = p.Name,
                TitleBn = p.NameBn,
                Subtitle = $"{off} on {p.ItemIds.Count} items - already in the price.",
                SubtitleBn = $"{Bn(p.ItemIds.Count.ToString())}টি পণ্যে {offBn} - দামেই ধরা আছে।",
                EndsAt = p.EndsAt,
            });
        }

        var terms = await _catalog.GetDeliveryTermsAsync(tenant.AccountId, tenant.BranchId, ct);

        if (terms?.FreeDeliveryAbove is { } free)
        {
            banners.Add(new OfferBanner
            {
                Kind = "delivery",
                Title = "Free delivery",
                TitleBn = "ফ্রি ডেলিভারি",
                Subtitle = $"On every order over ৳{Trim(free)}.",
                SubtitleBn = $"৳{Bn(Trim(free))}-এর বেশি প্রতিটি অর্ডারে।",
            });
        }

        return banners;
    }

    private static string Trim(decimal value) => value == Math.Truncate(value) ? value.ToString("0") : value.ToString("0.##");

    private static string Bn(string digits)
    {
        const string bengali = "০১২৩৪৫৬৭৮৯";
        var chars = digits.ToCharArray();

        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] >= '0' && chars[i] <= '9') chars[i] = bengali[chars[i] - '0'];
        }

        return new string(chars);
    }

    public async Task<CouponCheckResponse> CheckAsync(TenantContext tenant, string code, decimal orderAmount, int customerId, CancellationToken ct)
    {
        var result = await EvaluateAsync(tenant, code, orderAmount, customerId, ct);

        return new CouponCheckResponse
        {
            Valid = result.Coupon is not null,
            Code = result.Coupon?.Code ?? code.Trim().ToUpperInvariant(),
            Name = result.Coupon?.Name,
            NameBn = result.Coupon?.NameBn,
            DiscountAmount = result.Discount,
            Message = result.Message,
        };
    }

    public Task<PagedResult<CouponResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct) => _coupons.SearchAsync(tenant.AccountId, query, ct);

    public async Task<CouponResponse> GetAsync(TenantContext tenant, int couponId, CancellationToken ct) =>
        await _coupons.GetAsync(tenant.AccountId, couponId, ct) ?? throw new NotFoundException("Coupon");

    public async Task<CouponResponse> CreateAsync(TenantContext tenant, SaveCouponRequest request, CancellationToken ct)
    {
        var write = ToWrite(tenant, request);

        if (await _coupons.CodeExistsAsync(tenant.AccountId, write.Code, null, ct))
        {
            throw new ConflictException($"Coupon code '{write.Code}' already exists");
        }

        return await GetAsync(tenant, await _coupons.InsertAsync(tenant.AccountId, write, tenant.UserId, ct), ct);
    }

    public async Task<CouponResponse> UpdateAsync(TenantContext tenant, int couponId, SaveCouponRequest request, CancellationToken ct)
    {
        var write = ToWrite(tenant, request);

        if (await _coupons.CodeExistsAsync(tenant.AccountId, write.Code, couponId, ct))
        {
            throw new ConflictException($"Coupon code '{write.Code}' already exists");
        }

        if (!await _coupons.UpdateAsync(tenant.AccountId, couponId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Coupon");
        }

        return await GetAsync(tenant, couponId, ct);
    }

    public async Task DeleteAsync(TenantContext tenant, int couponId, CancellationToken ct)
    {
        if (!await _coupons.DeleteAsync(tenant.AccountId, couponId, tenant.UserId, ct))
        {
            throw new NotFoundException("Coupon");
        }
    }

    public Task<IReadOnlyList<PromotionResponse>> ListPromotionsAsync(TenantContext tenant, CancellationToken ct) => _coupons.ListPromotionsAsync(tenant.AccountId, ct);

    public async Task<PromotionResponse> CreatePromotionAsync(TenantContext tenant, SavePromotionRequest request, CancellationToken ct)
    {
        var id = await _coupons.InsertPromotionAsync(tenant.AccountId, ToWrite(tenant, request), tenant.UserId, ct);

        return (await _coupons.GetPromotionAsync(tenant.AccountId, id, ct))!;
    }

    public async Task<PromotionResponse> UpdatePromotionAsync(TenantContext tenant, int promotionId, SavePromotionRequest request, CancellationToken ct)
    {
        if (!await _coupons.UpdatePromotionAsync(tenant.AccountId, promotionId, ToWrite(tenant, request), tenant.UserId, ct))
        {
            throw new NotFoundException("Promotion");
        }

        return (await _coupons.GetPromotionAsync(tenant.AccountId, promotionId, ct))!;
    }

    public async Task DeletePromotionAsync(TenantContext tenant, int promotionId, CancellationToken ct)
    {
        if (!await _coupons.DeletePromotionAsync(tenant.AccountId, promotionId, tenant.UserId, ct))
        {
            throw new NotFoundException("Promotion");
        }
    }

    private static CouponWrite ToWrite(TenantContext tenant, SaveCouponRequest r)
    {
        ValidateDiscount(r.DiscountType, r.DiscountValue);
        EnsureBranch(tenant, r.BranchId);

        if (string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name))
        {
            throw new ValidationException("Code and name are required");
        }

        return new CouponWrite
        {
            BranchId = r.BranchId,
            Code = r.Code.Trim().ToUpperInvariant(),
            Name = r.Name.Trim(),
            NameBn = Clean(r.NameBn),
            DiscountType = r.DiscountType,
            DiscountValue = r.DiscountValue,
            MaxDiscountAmount = r.MaxDiscountAmount,
            MinOrderAmount = Math.Max(0m, r.MinOrderAmount),
            UsageLimit = r.UsageLimit,
            PerCustomerLimit = r.PerCustomerLimit,
            StartsAt = r.StartsAt,
            EndsAt = r.EndsAt,
            IsActive = r.IsActive,
        };
    }

    private static PromotionWrite ToWrite(TenantContext tenant, SavePromotionRequest r)
    {
        ValidateDiscount(r.DiscountType, r.DiscountValue);
        EnsureBranch(tenant, r.BranchId);

        if (string.IsNullOrWhiteSpace(r.Name))
        {
            throw new ValidationException("Name is required");
        }

        return new PromotionWrite
        {
            BranchId = r.BranchId,
            Name = r.Name.Trim(),
            NameBn = Clean(r.NameBn),
            DiscountType = r.DiscountType,
            DiscountValue = r.DiscountValue,
            StartsAt = r.StartsAt,
            EndsAt = r.EndsAt,
            IsActive = r.IsActive,
            ItemIds = r.ItemIds.Distinct().ToList(),
        };
    }

    private static void ValidateDiscount(byte type, decimal value)
    {
        if (type is not (DiscountType.Percent or DiscountType.Amount) || value <= 0 || (type == DiscountType.Percent && value > 100))
        {
            throw new ValidationException("Discount must be a percentage between 0 and 100, or a positive amount");
        }
    }

    private static void EnsureBranch(TenantContext tenant, int branchId)
    {
        if (branchId > 0 && !tenant.CanAccessBranch(branchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        if (branchId == 0 && !tenant.HasAllBranches)
        {
            throw new ForbiddenException("Only an account-wide role can create an offer for every branch");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
