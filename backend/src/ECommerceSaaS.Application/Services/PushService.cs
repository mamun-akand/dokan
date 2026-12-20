using System.Globalization;
using System.Text;
using ECommerceSaaS.Application.DTOs.Auth;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class PushService : IPushService
{
    private readonly IDeviceTokenRepository _devices;
    private readonly ICustomerRepository _customers;
    private readonly IPushSender _sender;
    private readonly TimeProvider _clock;
    private readonly ILogger<PushService> _logger;

    public PushService(IDeviceTokenRepository devices, ICustomerRepository customers, IPushSender sender, TimeProvider clock, ILogger<PushService> logger)
    {
        _devices = devices;
        _customers = customers;
        _sender = sender;
        _clock = clock;
        _logger = logger;
    }

    public Task RegisterDeviceAsync(TenantContext tenant, RegisterDeviceRequest request, CancellationToken ct) =>
        _devices.UpsertAsync(tenant.AccountId, tenant.UserId, request.Token.Trim(), request.Platform, request.Language, request.Sound, _clock.GetUtcNow().UtcDateTime, ct);

    public Task ForgetDeviceAsync(TenantContext tenant, ForgetDeviceRequest request, CancellationToken ct) =>
        _devices.RemoveAsync(tenant.AccountId, tenant.UserId, request.Token.Trim(), ct);

    public async Task NewOrderAsync(TenantContext tenant, OrderResponse order, CancellationToken ct)
    {
        try
        {
            var recipients = await _devices.ForNewOrderAsync(tenant.AccountId, order.BranchId, tenant.UserId, ct);
            await SendAsync(recipients, (language, sound) => ComposeNewOrder(order, language, sound, Data(order)), "new-order", order.OrderNo, ct, rings: true);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Order {OrderNo}: new-order push failed", order.OrderNo);
        }
    }

    public async Task OrderStatusAsync(TenantContext tenant, OrderResponse order, CancellationToken ct)
    {
        if (!Tells(order.Status))
        {
            return;
        }

        try
        {
            var customer = await _customers.GetAsync(tenant.AccountId, order.CustomerId, ct);

            if (customer is null || customer.UserId <= 0 || customer.UserId == tenant.UserId)
            {
                return;
            }

            var recipients = await _devices.ForUserAsync(tenant.AccountId, customer.UserId, ct);
            var data = Data(order);
            data["status"] = OrderStatus.ToName(order.Status);
            await SendAsync(recipients, (language, _) => ComposeStatus(order, language, data), OrderStatus.ToName(order.Status), order.OrderNo, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Order {OrderNo}: status push failed", order.OrderNo);
        }
    }

    public async Task OrderChangedAsync(TenantContext tenant, OrderResponse order, CancellationToken ct)
    {
        try
        {
            var recipients = await _devices.ForNewOrderAsync(tenant.AccountId, order.BranchId, tenant.UserId, ct);
            var data = Data(order);
            // A status keeps older apps from ringing it as a new order; "event" tells newer ones what happened.
            data["status"] = OrderStatus.ToName(order.Status);
            data["event"] = "changed";
            await SendAsync(recipients, (language, _) => ComposeChanged(order, language, data), "order-changed", order.OrderNo, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Order {OrderNo}: changed push failed", order.OrderNo);
        }
    }

    private static PushMessage ComposeChanged(OrderResponse order, string language, IReadOnlyDictionary<string, string> data)
    {
        var bangla = language == "bn";
        var total = order.TotalAmount == decimal.Truncate(order.TotalAmount) ? order.TotalAmount.ToString("#,0", CultureInfo.InvariantCulture) : order.TotalAmount.ToString("#,0.00", CultureInfo.InvariantCulture);
        var name = string.IsNullOrWhiteSpace(order.CustomerName) ? order.Shipping.Name : order.CustomerName;
        var title = bangla ? $"অর্ডার {order.OrderNo} পরিবর্তন হয়েছে" : $"Order {order.OrderNo} changed";
        var body = bangla ? $"{name} পণ্য বদলেছেন · ৳{BanglaDigits(total)}" : $"{name} changed the items · ৳{total}";

        return new PushMessage(title, body, data, $"/?order={order.HeaderId}");
    }

    private static bool Tells(byte status) =>
        status is OrderStatus.Confirmed or OrderStatus.Processing or OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Returned;

    private async Task SendAsync(IReadOnlyList<DeviceRecipient> recipients, Func<string, string, PushMessage> compose, string kind, string orderNo, CancellationToken ct, bool rings = false)
    {
        if (recipients.Count == 0)
        {
            return;
        }

        var batches =
            from r in recipients
            group r.Token by new { r.Language, r.Sound, Ring = r.Platform == DevicePlatforms.AndroidRing } into g
            select new { g.Key.Language, g.Key.Sound, g.Key.Ring, Tokens = g.Distinct().ToList() };

        var dead = new List<string>();

        foreach (var batch in batches)
        {
            var message = compose(batch.Language, batch.Sound);

            // A new order on a phone that can ring it like a call - unless the shop chose silence.
            if (rings && batch.Ring && PushSounds.Choices.Contains(message.Sound))
            {
                message = message with { Ring = true, Data = new Dictionary<string, string>(message.Data) { ["lang"] = batch.Language } };
            }

            dead.AddRange(await _sender.SendAsync(batch.Tokens, message, ct));
        }

        if (dead.Count > 0)
        {
            await _devices.RemoveTokensAsync(dead, ct);
        }

        _logger.LogInformation("Order {OrderNo}: {Kind} push sent to {Devices} device(s), {Dead} dead token(s) dropped", orderNo, kind, recipients.Count, dead.Count);
    }

    // The order itself rides along, in the shape of a list row, so the phone can show the change
    // the instant the notification lands instead of fetching first (and waiting for the database).
    private static Dictionary<string, string> Data(OrderResponse order) => new()
    {
        ["type"] = "order",
        ["headerId"] = order.HeaderId.ToString(CultureInfo.InvariantCulture),
        ["orderNo"] = order.OrderNo,
        ["branchId"] = order.BranchId.ToString(CultureInfo.InvariantCulture),
        ["summary"] = System.Text.Json.JsonSerializer.Serialize(new OrderListResponse
        {
            HeaderId = order.HeaderId,
            OrderNo = order.OrderNo,
            OrderDate = order.OrderDate,
            Status = order.Status,
            StatusName = order.StatusName,
            BranchId = order.BranchId,
            CustomerId = order.CustomerId,
            CustomerName = order.CustomerName,
            TotalAmount = order.TotalAmount,
            ItemCount = order.Rows.Count,
            PaymentMethod = order.PaymentMethod,
            PaymentStatus = order.PaymentStatus,
            PaidAmount = order.Payment?.PaidAmount ?? 0,
            FirstImageUrl = order.Rows.Count > 0 ? order.Rows[0].ImageUrl : null,
        }, JsonOptions),
    };

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new(System.Text.Json.JsonSerializerDefaults.Web);

    private static PushMessage ComposeNewOrder(OrderResponse order, string language, string sound, IReadOnlyDictionary<string, string> data)
    {
        var bangla = language == "bn";
        var items = order.Rows.Count;
        var total = order.TotalAmount == decimal.Truncate(order.TotalAmount) ? order.TotalAmount.ToString("#,0", CultureInfo.InvariantCulture) : order.TotalAmount.ToString("#,0.00", CultureInfo.InvariantCulture);
        var name = string.IsNullOrWhiteSpace(order.CustomerName) ? order.Shipping.Name : order.CustomerName;

        var title = bangla ? $"নতুন অর্ডার {order.OrderNo}" : $"New order {order.OrderNo}";
        var body = bangla
            ? $"{name} · ৳{BanglaDigits(total)} · {BanglaDigits(items.ToString(CultureInfo.InvariantCulture))}টি পণ্য"
            : $"{name} · ৳{total} · {items} {(items == 1 ? "item" : "items")}";

        return new PushMessage(title, body, data, $"/?order={order.HeaderId}", PushSounds.IsValid(sound) ? sound : PushSounds.Default);
    }

    private static PushMessage ComposeStatus(OrderResponse order, string language, IReadOnlyDictionary<string, string> data)
    {
        var bangla = language == "bn";
        var no = order.OrderNo;
        var reason = string.IsNullOrWhiteSpace(order.CancelReason) ? null : order.CancelReason;

        var (title, body) = order.Status switch
        {
            OrderStatus.Confirmed => bangla
                ? ($"অর্ডার {no} নিশ্চিত হয়েছে", "দোকান আপনার অর্ডার গ্রহণ করেছে")
                : ($"Order {no} confirmed", "The shop has accepted your order"),
            OrderStatus.Processing => bangla
                ? ($"অর্ডার {no} প্যাক হচ্ছে", "আপনার জিনিসগুলো গোছানো হচ্ছে")
                : ($"Order {no} is being packed", "Your items are being put together"),
            OrderStatus.OutForDelivery => bangla
                ? ($"অর্ডার {no} পথে আছে", "রাইডার আপনার অর্ডার নিয়ে রওনা দিয়েছে")
                : ($"Order {no} is on its way", "The rider has left with your order"),
            OrderStatus.Delivered => bangla
                ? ($"অর্ডার {no} ডেলিভারি হয়েছে", "আমাদের সাথে কেনাকাটার জন্য ধন্যবাদ")
                : ($"Order {no} delivered", "Thank you for shopping with us"),
            OrderStatus.Cancelled => bangla
                ? ($"অর্ডার {no} বাতিল হয়েছে", reason ?? "দোকান অর্ডারটি বাতিল করেছে")
                : ($"Order {no} cancelled", reason ?? "The shop cancelled the order"),
            _ => bangla
                ? ($"অর্ডার {no} ফেরত হয়েছে", "জিনিসগুলো দোকানে ফিরে এসেছে")
                : ($"Order {no} returned", "The items came back to the shop"),
        };

        return new PushMessage(title, body, data, $"/?order={order.HeaderId}");
    }

    private static string BanglaDigits(string text)
    {
        const string digits = "০১২৩৪৫৬৭৮৯";
        var buffer = new StringBuilder(text.Length);

        foreach (var c in text)
        {
            buffer.Append(c is >= '0' and <= '9' ? digits[c - '0'] : c);
        }

        return buffer.ToString();
    }
}
