using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Models;
using Moq;

namespace ECommerceSaaS.UnitTests;

public sealed class PricingServiceTests
{
    private const int AccountId = 1001;
    private const int BranchId = 10;
    private const int ItemId = 500;
    private const int VariantId = 900;

    private readonly Mock<IPricingRepository> _prices = new();
    private readonly DateTime _now = new(2026, 9, 11, 12, 0, 0, DateTimeKind.Utc);

    private PricingService CreateService() => new(_prices.Object, new FakeTimeProvider(_now));

    private static TenantContext Tenant(int branchId = BranchId) => new()
    {
        AccountId = AccountId,
        UserId = 7,
        BranchId = branchId,
    };

    private void ItemCosts(decimal sellingPrice, decimal mrp = 2000m, decimal tax = 5m) =>
        _prices.Setup(p => p.GetItemPricesAsync(AccountId, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ItemPriceRow(ItemId, sellingPrice, mrp, tax)]);

    private void VariantCosts(decimal? sellingPrice) =>
        _prices.Setup(p => p.GetVariantPricesAsync(AccountId, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new VariantPriceRow(VariantId, ItemId, sellingPrice)]);

    private void OverridesAre(params BranchPriceRow[] rows) =>
        _prices.Setup(p => p.GetActiveOverridesAsync(AccountId, BranchId, It.IsAny<IReadOnlyList<int>>(), _now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

    [Fact]
    public async Task With_no_override_and_no_variant_the_item_price_stands()
    {
        ItemCosts(1850m);
        OverridesAre();

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, 0, default);

        Assert.NotNull(price);
        Assert.Equal(1850m, price.SellingPrice);
        Assert.Equal(PriceSources.Item, price.Source);
    }

    [Fact]
    public async Task A_variant_with_its_own_price_beats_the_item_price()
    {
        ItemCosts(1850m);
        VariantCosts(1950m);
        OverridesAre();

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, VariantId, default);

        Assert.Equal(1950m, price!.SellingPrice);
        Assert.Equal(PriceSources.Variant, price.Source);
    }

    [Fact]
    public async Task A_variant_without_a_price_falls_through_to_the_item()
    {
        ItemCosts(1850m);
        VariantCosts(null);
        OverridesAre();

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, VariantId, default);

        Assert.Equal(1850m, price!.SellingPrice);
        Assert.Equal(PriceSources.Item, price.Source);
    }

    [Fact]
    public async Task A_branch_override_beats_everything_else()
    {
        ItemCosts(1850m);
        OverridesAre(new BranchPriceRow(1, ItemId, 0, 1699m, _now.AddDays(-1), null));

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, 0, default);

        Assert.Equal(1699m, price!.SellingPrice);
        Assert.Equal(PriceSources.BranchOverride, price.Source);
    }

    [Fact]
    public async Task An_item_level_override_does_not_reprice_a_variant()
    {
        ItemCosts(1850m);
        VariantCosts(1950m);
        OverridesAre(new BranchPriceRow(1, ItemId, 0, 1699m, null, null));

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, VariantId, default);

        Assert.Equal(1950m, price!.SellingPrice);
        Assert.Equal(PriceSources.Variant, price.Source);
    }

    [Fact]
    public async Task When_two_overrides_overlap_the_one_that_started_later_wins()
    {
        ItemCosts(1850m);
        OverridesAre(
            new BranchPriceRow(1, ItemId, 0, 1700m, _now.AddDays(-10), null),
            new BranchPriceRow(2, ItemId, 0, 1500m, _now.AddDays(-1), null));

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, 0, default);

        Assert.Equal(1500m, price!.SellingPrice);
    }

    [Fact]
    public async Task A_caller_holding_no_branch_gets_the_catalog_price_and_no_override_query()
    {
        ItemCosts(1850m);

        var price = await CreateService().ResolveAsync(Tenant(branchId: 0), ItemId, 0, default);

        Assert.Equal(1850m, price!.SellingPrice);
        _prices.Verify(
            p => p.GetActiveOverridesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task An_item_from_another_account_has_no_price_rather_than_a_free_one()
    {
        _prices.Setup(p => p.GetItemPricesAsync(AccountId, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        OverridesAre();

        var price = await CreateService().ResolveAsync(Tenant(), ItemId, 0, default);

        Assert.Null(price);
    }

    [Fact]
    public async Task Pricing_a_page_of_items_costs_three_queries_whatever_its_size()
    {
        var itemIds = Enumerable.Range(1, 50).ToList();

        _prices.Setup(p => p.GetItemPricesAsync(AccountId, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(itemIds.Select(id => new ItemPriceRow(id, 100m, 120m, 5m)).ToList());
        _prices.Setup(p => p.GetActiveOverridesAsync(AccountId, BranchId, It.IsAny<IReadOnlyList<int>>(), _now, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var keys = itemIds.Select(id => new PriceKey(id, 0)).ToList();
        var resolved = await CreateService().ResolveManyAsync(Tenant(), keys, default);

        Assert.Equal(50, resolved.Count);
        _prices.Verify(p => p.GetItemPricesAsync(AccountId, It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()), Times.Once);
        _prices.Verify(p => p.GetActiveOverridesAsync(AccountId, BranchId, It.IsAny<IReadOnlyList<int>>(), _now, It.IsAny<CancellationToken>()), Times.Once);
        _prices.Verify(p => p.GetVariantPricesAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
