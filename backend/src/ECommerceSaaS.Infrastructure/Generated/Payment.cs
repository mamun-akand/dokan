using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Payment
{
    public int PaymentId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int OrderHeaderId { get; set; }

    public int CustomerId { get; set; }

    public byte Method { get; set; }

    public string Provider { get; set; } = null!;

    public decimal Amount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RefundedAmount { get; set; }

    public byte Status { get; set; }

    public string? ProviderReference { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
