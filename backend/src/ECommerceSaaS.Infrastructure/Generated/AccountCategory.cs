using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class AccountCategory
{
    public int AccountId { get; set; }

    public int CategoryId { get; set; }

    public bool IsActive { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int UpdatedBy { get; set; }
}
