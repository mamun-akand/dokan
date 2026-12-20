using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed record PricedLine(
    CartLine Line,
    SellableItem? Item,
    ResolvedPrice? Price,
    decimal Available,
    decimal LineAmount,
    decimal Discount,
    ActivePromotion? Promotion,
    decimal Tax,
    decimal LineTotal)
{
    public bool Sellable => Item is { IsActive: true, IsSellableOnline: true } && Price is not null;
    public bool PriceChanged => Price is not null && Price.SellingPrice != Line.AddedRate;
}

public sealed record PricedCart(
    CartHeader Header,
    IReadOnlyList<PricedLine> Lines,
    IReadOnlyList<CartIssue> Issues,
    CouponRow? Coupon,
    CartSummary Summary,
    DeliveryTerms Terms)
{
    public bool Blocked => Issues.Any(i => i.Code != CartIssueCodes.PriceChanged);
    public bool HasPriceChanges => Issues.Any(i => i.Code == CartIssueCodes.PriceChanged);
}

public static class CartIssueCodes
{
    public const string Unavailable = "Unavailable";
    public const string OutOfStock = "OutOfStock";
    public const string InsufficientStock = "InsufficientStock";
    public const string PriceChanged = "PriceChanged";
}

public sealed class CartPricer
{
    private readonly ICatalogLookupRepository _catalog;
    private readonly IPricingService _pricing;
    private readonly IStockRepository _stock;
    private readonly CouponService _coupons;
    private readonly TimeProvider _clock;

    public CartPricer(ICatalogLookupRepository catalog, IPricingService pricing, IStockRepository stock, CouponService coupons, TimeProvider clock)
    {
        _catalog = catalog;
        _pricing = pricing;
        _stock = stock;
        _coupons = coupons;
        _clock = clock;
    }

    public async Task<PricedCart> PriceAsync(TenantContext tenant, CartHeader header, IReadOnlyList<CartLine> lines, CancellationToken ct)
    {
        var keys = lines.Select(l => new PriceKey(l.ItemId, l.VariantId)).Distinct().ToList();
        var itemIds = keys.Select(k => k.ItemId).Distinct().ToList();
        var now = _clock.GetUtcNow().UtcDateTime;

        var items = keys.Count == 0 ? [] : await _catalog.GetSellableAsync(tenant.AccountId, keys, ct);
        var prices = await _pricing.ResolveManyAsync(tenant, keys, ct);
        var levels = keys.Count == 0 ? [] : await _stock.GetLevelsAsync(tenant.AccountId, keys.Select(k => new StockKey(header.WarehouseId, k.ItemId, k.VariantId)).ToList(), ct);
        var promotions = keys.Count == 0 ? [] : await _catalog.GetActivePromotionsAsync(tenant.AccountId, header.BranchId, itemIds, now, ct);
        var terms = await _catalog.GetDeliveryTermsAsync(tenant.AccountId, header.BranchId, ct) ?? new DeliveryTerms(0m, null);

        var itemByKey = items.ToDictionary(i => new PriceKey(i.ItemId, i.VariantId));
        var levelByKey = levels.ToDictionary(l => new PriceKey(l.ItemId, l.VariantId), l => l.Available);
        var promotionByItem = BestPromotions(promotions, header.BranchId);

        var priced = new List<PricedLine>(lines.Count);
        var issues = new List<CartIssue>();

        foreach (var line in lines)
        {
            var key = new PriceKey(line.ItemId, line.VariantId);
            itemByKey.TryGetValue(key, out var item);
            prices.TryGetValue(key, out var price);
            var available = levelByKey.GetValueOrDefault(key, 0m);

            if (item is null || price is null || !item.IsActive || !item.IsSellableOnline)
            {
                priced.Add(new PricedLine(line, item, price, available, 0m, 0m, null, 0m, 0m));
                issues.Add(new CartIssue { CartItemId = line.CartItemId, Code = CartIssueCodes.Unavailable, Message = "This item is no longer available" });
                continue;
            }

            var rate = Money.Rate(price.SellingPrice);
            var amount = Money.Round(line.Quantity * rate);
            promotionByItem.TryGetValue(line.ItemId, out var promotion);
            var discount = promotion is null ? 0m : PromotionDiscount(promotion, line.Quantity, amount);
            var tax = Money.Tax(amount - discount, item.TaxPercentage);

            priced.Add(new PricedLine(line, item, price, available, amount, discount, promotion, tax, amount - discount + tax));

            if (available <= 0)
            {
                issues.Add(new CartIssue { CartItemId = line.CartItemId, Code = CartIssueCodes.OutOfStock, Message = "Out of stock", Available = 0 });
            }
            else if (available < line.Quantity)
            {
                issues.Add(new CartIssue { CartItemId = line.CartItemId, Code = CartIssueCodes.InsufficientStock, Message = $"Only {available:0.##} left", Available = available });
            }

            if (rate != line.AddedRate)
            {
                issues.Add(new CartIssue { CartItemId = line.CartItemId, Code = CartIssueCodes.PriceChanged, Message = "The price has changed since you added this" });
            }
        }

        var sellable = priced.Where(p => p.Sellable).ToList();
        var subTotal = sellable.Sum(p => p.LineAmount - p.Discount);
        var lineDiscount = sellable.Sum(p => p.Discount);
        var taxTotal = sellable.Sum(p => p.Tax);

        var coupon = await _coupons.EvaluateAsync(tenant, header.CouponCode, subTotal, header.CustomerId, ct);
        var afterCoupon = subTotal - coupon.Discount;
        var delivery = sellable.Count == 0 ? 0m
            : terms.FreeDeliveryAbove is { } free && afterCoupon >= free ? 0m
            : Money.Round(terms.DeliveryCharge);

        var summary = new CartSummary
        {
            ItemCount = sellable.Count,
            SubTotal = subTotal,
            LineDiscount = lineDiscount,
            CouponCode = coupon.Coupon?.Code ?? header.CouponCode,
            CouponDiscount = coupon.Discount,
            CouponMessage = coupon.Message,
            TaxAmount = taxTotal,
            DeliveryCharge = delivery,
            FreeDeliveryAbove = terms.FreeDeliveryAbove,
            Total = Money.Round(afterCoupon + taxTotal + delivery),
            Savings = Money.Round(sellable.Sum(p => Math.Max(0m, p.Price!.Mrp - p.Price.SellingPrice) * p.Line.Quantity) + lineDiscount + coupon.Discount),
        };

        return new PricedCart(header, priced, issues, coupon.Coupon, summary, terms);
    }

    public static CartResponse ToResponse(PricedCart cart) => new()
    {
        CartId = cart.Header.CartId,
        BranchId = cart.Header.BranchId,
        WarehouseId = cart.Header.WarehouseId,
        Items = cart.Lines.Select(p => new CartLineResponse
        {
            CartItemId = p.Line.CartItemId,
            ItemId = p.Line.ItemId,
            VariantId = p.Line.VariantId,
            Name = p.Item?.Name ?? string.Empty,
            NameBn = p.Item?.NameBn,
            VariantName = p.Item?.VariantName,
            VariantNameBn = p.Item?.VariantNameBn,
            ImageUrl = p.Item?.ImageUrl,
            UnitShortName = p.Item?.UnitShortName,
            UnitShortNameBn = p.Item?.UnitShortNameBn,
            Quantity = p.Line.Quantity,
            Rate = p.Price?.SellingPrice ?? 0m,
            Mrp = p.Price?.Mrp ?? 0m,
            AddedRate = p.Line.AddedRate,
            PriceChanged = p.PriceChanged,
            LineAmount = p.LineAmount,
            DiscountAmount = p.Discount,
            PromotionName = p.Promotion?.Name,
            PromotionNameBn = p.Promotion?.NameBn,
            TaxAmount = p.Tax,
            LineTotal = p.LineTotal,
            Available = p.Available,
            IsSellable = p.Sellable,
        }).ToList(),
        Issues = cart.Issues,
        Summary = cart.Summary,
        CanCheckout = cart.Lines.Count > 0 && !cart.Blocked,
    };

    private static Dictionary<int, ActivePromotion> BestPromotions(IReadOnlyList<ActivePromotion> promotions, int branchId)
    {
        var best = new Dictionary<int, ActivePromotion>();

        foreach (var p in promotions.OrderByDescending(p => p.BranchId == branchId).ThenByDescending(p => p.DiscountType == DiscountType.Percent ? p.DiscountValue * 1000m : p.DiscountValue))
        {
            best.TryAdd(p.ItemId, p);
        }

        return best;
    }

    private static decimal PromotionDiscount(ActivePromotion promotion, decimal quantity, decimal amount) =>
        promotion.DiscountType == DiscountType.Percent
            ? Money.Discount(DiscountType.Percent, promotion.DiscountValue, amount)
            : Money.Discount(DiscountType.Amount, Money.Round(promotion.DiscountValue * quantity), amount);
}
