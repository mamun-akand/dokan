namespace ECommerceSaaS.Shared.Constants;

public static class InventoryTransactionType
{
    public const byte OpeningStock = 1;
    public const byte Purchase = 2;
    public const byte PurchaseReturn = 3;
    public const byte Sales = 4;
    public const byte SalesReturn = 5;
    public const byte AdjustmentPositive = 6;
    public const byte AdjustmentNegative = 7;
    public const byte TransferOut = 8;
    public const byte TransferIn = 9;
    public const byte DamageLoss = 10;

    public static short DirectionOf(byte type) => type switch
    {
        OpeningStock or Purchase or SalesReturn or AdjustmentPositive or TransferIn => 1,
        PurchaseReturn or Sales or AdjustmentNegative or TransferOut or DamageLoss => -1,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown inventory transaction type"),
    };

    public static bool RequiresReason(byte type) => type is AdjustmentPositive or AdjustmentNegative or DamageLoss;

    public static string ToName(byte type) => type switch
    {
        OpeningStock => "OpeningStock",
        Purchase => "Purchase",
        PurchaseReturn => "PurchaseReturn",
        Sales => "Sales",
        SalesReturn => "SalesReturn",
        AdjustmentPositive => "AdjustmentPositive",
        AdjustmentNegative => "AdjustmentNegative",
        TransferOut => "TransferOut",
        TransferIn => "TransferIn",
        DamageLoss => "DamageLoss",
        _ => "Unknown",
    };
}

public static class DocumentStatus
{
    public const byte Draft = 1;
    public const byte Posted = 2;
    public const byte Cancelled = 3;
}

public static class CartStatus
{
    public const byte Active = 1;
    public const byte CheckedOut = 2;
    public const byte Abandoned = 3;
}

/// <summary>Where an order came from.</summary>
public static class OrderChannel
{
    /// <summary>A customer ordered in the app or on the website.</summary>
    public const byte App = 1;

    /// <summary>Staff rang it up at the counter (a walk-in, or an order by phone or social media).</summary>
    public const byte Counter = 2;
}

/// <summary>An item a customer asked for that the shop does not list.</summary>
public static class OrderRequestStatus
{
    public const byte Asked = 1;
    public const byte Added = 2;
    public const byte NotAvailable = 3;

    public static string ToName(byte status) => status switch
    {
        Added => "Added",
        NotAvailable => "NotAvailable",
        _ => "Asked",
    };
}

public static class OrderStatus
{
    public const byte Draft = 1;
    public const byte Pending = 2;
    public const byte Confirmed = 3;
    public const byte Processing = 4;
    public const byte Shipped = 5;
    public const byte OutForDelivery = 6;
    public const byte Delivered = 7;
    public const byte Completed = 8;
    public const byte Cancelled = 9;
    public const byte Returned = 10;

    private static readonly Dictionary<byte, byte[]> Allowed = new()
    {
        [Draft] = [Pending, Cancelled],
        [Pending] = [Confirmed, Cancelled],
        [Confirmed] = [Processing, Cancelled],
        [Processing] = [Shipped, Cancelled],
        [Shipped] = [OutForDelivery],
        [OutForDelivery] = [Delivered],
        [Delivered] = [Completed, Returned],
        [Completed] = [],
        [Cancelled] = [],
        [Returned] = [],
    };

    public static bool CanTransition(byte from, byte to) => Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static bool HoldsStock(byte status) => status is Pending or Confirmed or Processing or Shipped or OutForDelivery;

    public static bool CustomerMayCancel(byte status) => status is Pending or Confirmed;

    public static string ToName(byte status) => status switch
    {
        Draft => "Draft",
        Pending => "Pending",
        Confirmed => "Confirmed",
        Processing => "Processing",
        Shipped => "Shipped",
        OutForDelivery => "OutForDelivery",
        Delivered => "Delivered",
        Completed => "Completed",
        Cancelled => "Cancelled",
        Returned => "Returned",
        _ => "Unknown",
    };

    public static byte? Parse(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        "draft" => Draft,
        "pending" => Pending,
        "confirmed" => Confirmed,
        "processing" => Processing,
        "shipped" => Shipped,
        "outfordelivery" => OutForDelivery,
        "delivered" => Delivered,
        "completed" => Completed,
        "cancelled" => Cancelled,
        "returned" => Returned,
        _ => null,
    };
}

public static class PaymentMethod
{
    public const byte CashOnDelivery = 1;
    public const byte Online = 2;

    public static string ToName(byte method) => method == Online ? "Online" : "CashOnDelivery";
}

public static class PaymentStatus
{
    public const byte Pending = 1;
    public const byte Paid = 2;
    public const byte Failed = 3;
    public const byte Refunded = 4;
    public const byte PartiallyRefunded = 5;
    public const byte PartiallyPaid = 6;

    public static bool IsOwed(byte status) => status is Pending or PartiallyPaid;

    public static string ToName(byte status) => status switch
    {
        Pending => "Pending",
        Paid => "Paid",
        Failed => "Failed",
        Refunded => "Refunded",
        PartiallyRefunded => "PartiallyRefunded",
        PartiallyPaid => "PartiallyPaid",
        _ => "Unknown",
    };
}

public static class PaymentTransactionType
{
    public const byte Charge = 1;
    public const byte Refund = 2;
}

public static class PaymentTransactionStatus
{
    public const byte Pending = 1;
    public const byte Succeeded = 2;
    public const byte Failed = 3;
}

public static class DeliveryStatus
{
    public const byte Pending = 1;
    public const byte Assigned = 2;
    public const byte PickedUp = 3;
    public const byte OutForDelivery = 4;
    public const byte Delivered = 5;
    public const byte Failed = 6;
    public const byte Returned = 7;

    private static readonly Dictionary<byte, byte[]> Allowed = new()
    {
        [Pending] = [Assigned, Failed],
        [Assigned] = [PickedUp, Failed],
        [PickedUp] = [OutForDelivery, Failed],
        [OutForDelivery] = [Delivered, Failed],
        [Delivered] = [Returned],
        [Failed] = [Assigned, Returned],
        [Returned] = [],
    };

    public static bool CanTransition(byte from, byte to) => Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static string ToName(byte status) => status switch
    {
        Pending => "Pending",
        Assigned => "Assigned",
        PickedUp => "PickedUp",
        OutForDelivery => "OutForDelivery",
        Delivered => "Delivered",
        Failed => "Failed",
        Returned => "Returned",
        _ => "Unknown",
    };

    public static byte? Parse(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        "pending" => Pending,
        "assigned" => Assigned,
        "pickedup" => PickedUp,
        "outfordelivery" => OutForDelivery,
        "delivered" => Delivered,
        "failed" => Failed,
        "returned" => Returned,
        _ => null,
    };
}

public static class DiscountType
{
    public const byte Percent = 1;
    public const byte Amount = 2;
}

public static class SeriesCodes
{
    public const string Order = "ORDER";
    public const string Purchase = "PURCHASE";
    public const string Inventory = "INVENTORY";
    public const string Customer = "CUSTOMER";
    public const string Item = "ITEM";
}

public static class PaymentProviders
{
    public const string Cash = "cash";
    public const string Mock = "mock";
}
