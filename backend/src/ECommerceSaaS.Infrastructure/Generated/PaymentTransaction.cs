using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class PaymentTransaction
{
    public long TransactionId { get; set; }

    public int PaymentId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public byte Type { get; set; }

    public decimal Amount { get; set; }

    public byte Status { get; set; }

    public string Provider { get; set; } = null!;

    public string ProviderTransactionId { get; set; } = null!;

    public string? Payload { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
