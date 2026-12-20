using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Promotion
{
    public int PromotionId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string Name { get; set; } = null!;

    public string? NameBn { get; set; }

    public byte DiscountType { get; set; }

    public decimal DiscountValue { get; set; }

    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
