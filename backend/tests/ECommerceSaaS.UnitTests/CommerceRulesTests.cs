using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Constants;

namespace ECommerceSaaS.UnitTests;

public sealed class CommerceRulesTests
{
    [Theory]
    [InlineData(1.005, 1.01)]
    [InlineData(2.675, 2.68)]
    [InlineData(-1.005, -1.01)]
    [InlineData(10.0, 10.0)]
    public void Amounts_round_half_away_from_zero_to_two_places(decimal input, decimal expected) =>
        Assert.Equal(expected, Money.Round(input));

    [Fact]
    public void A_percentage_discount_is_capped_and_never_exceeds_the_amount()
    {
        Assert.Equal(41.50m, Money.Discount(DiscountType.Percent, 10, 415m, cap: 100m));
        Assert.Equal(100m, Money.Discount(DiscountType.Percent, 10, 2000m, cap: 100m));
        Assert.Equal(50m, Money.Discount(DiscountType.Amount, 80, 50m));
        Assert.Equal(0m, Money.Discount(DiscountType.Amount, -5, 50m));
    }

    [Fact]
    public void Tax_is_applied_to_the_discounted_line()
    {
        Assert.Equal(4.75m, Money.Tax(95m, 5m));
        Assert.Equal(0m, Money.Tax(95m, 0m));
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.Completed, OrderStatus.Returned, false)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Returned, true)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Pending, false)]
    public void Only_the_transitions_in_the_table_are_allowed(byte from, byte to, bool allowed) =>
        Assert.Equal(allowed, OrderStatus.CanTransition(from, to));

    [Fact]
    public void A_customer_may_cancel_only_before_the_shop_starts_packing()
    {
        Assert.True(OrderStatus.CustomerMayCancel(OrderStatus.Pending));
        Assert.True(OrderStatus.CustomerMayCancel(OrderStatus.Confirmed));
        Assert.False(OrderStatus.CustomerMayCancel(OrderStatus.Processing));
        Assert.False(OrderStatus.CustomerMayCancel(OrderStatus.Delivered));
    }

    [Fact]
    public void Every_transaction_type_has_exactly_one_direction()
    {
        Assert.Equal(1, InventoryTransactionType.DirectionOf(InventoryTransactionType.OpeningStock));
        Assert.Equal(1, InventoryTransactionType.DirectionOf(InventoryTransactionType.Purchase));
        Assert.Equal(-1, InventoryTransactionType.DirectionOf(InventoryTransactionType.Sales));
        Assert.Equal(1, InventoryTransactionType.DirectionOf(InventoryTransactionType.SalesReturn));
        Assert.Equal(-1, InventoryTransactionType.DirectionOf(InventoryTransactionType.TransferOut));
        Assert.Equal(1, InventoryTransactionType.DirectionOf(InventoryTransactionType.TransferIn));
        Assert.Equal(-1, InventoryTransactionType.DirectionOf(InventoryTransactionType.DamageLoss));
        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryTransactionType.DirectionOf(99));
    }

    [Fact]
    public void Adjustments_and_damage_need_a_reason()
    {
        Assert.True(InventoryTransactionType.RequiresReason(InventoryTransactionType.AdjustmentNegative));
        Assert.True(InventoryTransactionType.RequiresReason(InventoryTransactionType.DamageLoss));
        Assert.False(InventoryTransactionType.RequiresReason(InventoryTransactionType.Purchase));
    }

    [Fact]
    public void Delivery_can_be_retried_after_a_failure_but_not_undone_after_success()
    {
        Assert.True(DeliveryStatus.CanTransition(DeliveryStatus.Failed, DeliveryStatus.Assigned));
        Assert.False(DeliveryStatus.CanTransition(DeliveryStatus.Delivered, DeliveryStatus.OutForDelivery));
        Assert.Equal(DeliveryStatus.OutForDelivery, DeliveryStatus.Parse("outForDelivery"));
        Assert.Null(OrderStatus.Parse("teleported"));
    }
}
