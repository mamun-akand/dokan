using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class DeviceToken
{
    public long DeviceTokenId { get; set; }

    public int AccountId { get; set; }

    public int UserId { get; set; }

    public string Token { get; set; } = null!;

    public string Platform { get; set; } = null!;

    public string Language { get; set; } = null!;

    public string Sound { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime LastSeenAt { get; set; }
}
