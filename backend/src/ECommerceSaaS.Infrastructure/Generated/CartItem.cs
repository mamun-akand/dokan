using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class CartItem
{
    public int CartItemId { get; set; }

    public int CartId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int ItemId { get; set; }

    public int VariantId { get; set; }

    public decimal Quantity { get; set; }

    public decimal AddedRate { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
