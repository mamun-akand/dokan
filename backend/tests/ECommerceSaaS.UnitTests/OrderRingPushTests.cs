using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ECommerceSaaS.UnitTests;

public sealed class OrderRingPushTests
{
    [Fact]
    public async Task A_new_order_rings_like_a_call_only_on_phones_that_can_and_want_it()
    {
        var sent = await NewOrderToAsync(
            new DeviceRecipient(2, "ring-alarm", "bn", "alarm", DevicePlatforms.AndroidRing),
            new DeviceRecipient(3, "old-android", "bn", "alarm", DevicePlatforms.Android),
            new DeviceRecipient(4, "ring-silent", "bn", PushSounds.Off, DevicePlatforms.AndroidRing),
            new DeviceRecipient(5, "iphone", "en", "chime", DevicePlatforms.Ios));

        Assert.True(sent["ring-alarm"].Ring);
        Assert.Equal("bn", sent["ring-alarm"].Data["lang"]);

        // An older build keeps the notification it knows how to show; silence stays silence.
        Assert.False(sent["old-android"].Ring);
        Assert.False(sent["ring-silent"].Ring);
        Assert.False(sent["iphone"].Ring);
    }

    [Fact]
    public void Only_known_platforms_may_register()
    {
        Assert.True(DevicePlatforms.IsValid("android-ring"));
        Assert.True(DevicePlatforms.IsValid("android"));
        Assert.False(DevicePlatforms.IsValid("windows"));
    }

    private static async Task<Dictionary<string, PushMessage>> NewOrderToAsync(params DeviceRecipient[] recipients)
    {
        var devices = new Mock<IDeviceTokenRepository>();
        devices.Setup(d => d.ForNewOrderAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(recipients);

        var sent = new Dictionary<string, PushMessage>();
        var sender = new Mock<IPushSender>();
        sender.Setup(s => s.SendAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<PushMessage>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<string>, PushMessage, CancellationToken>((tokens, message, _) =>
            {
                foreach (var token in tokens)
                {
                    sent[token] = message;
                }
            })
            .ReturnsAsync([]);

        var push = new PushService(devices.Object, Mock.Of<ICustomerRepository>(), sender.Object, TimeProvider.System, NullLogger<PushService>.Instance);
        var tenant = new TenantContext { AccountId = 1, UserId = 1, BranchId = 1 };
        await push.NewOrderAsync(tenant, new OrderResponse { HeaderId = 7, OrderNo = "N-7", CustomerName = "Rahim", TotalAmount = 250 }, CancellationToken.None);
        return sent;
    }
}
