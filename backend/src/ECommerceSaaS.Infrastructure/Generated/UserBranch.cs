using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class UserBranch
{
    public int UserBranchId { get; set; }

    public int UserId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
