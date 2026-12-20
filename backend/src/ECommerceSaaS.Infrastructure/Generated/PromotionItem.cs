using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class PromotionItem
{
    public int PromotionItemId { get; set; }

    public int PromotionId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int ItemId { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }
}
