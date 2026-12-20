namespace ECommerceSaaS.Application.Services;

public static class Money
{
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static decimal Rate(decimal rate) => Math.Round(rate, 4, MidpointRounding.AwayFromZero);

    public static decimal Discount(byte discountType, decimal value, decimal amount, decimal? cap = null)
    {
        var discount = discountType == Shared.Constants.DiscountType.Percent ? amount * value / 100m : value;

        if (cap is { } max && discount > max)
        {
            discount = max;
        }

        return Round(Math.Min(Math.Max(discount, 0m), amount));
    }

    public static decimal Tax(decimal taxable, decimal taxPercentage) => Round(taxable * taxPercentage / 100m);
}
