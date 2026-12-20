using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class VerificationCode
{
    public long CodeId { get; set; }

    public int AccountId { get; set; }

    public int UserId { get; set; }

    public byte Channel { get; set; }

    public string Target { get; set; } = null!;

    public string Code { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public int Attempts { get; set; }

    public DateTime CreatedAt { get; set; }
}
