using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class RolePermission
{
    public int RolePermissionId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int RoleId { get; set; }

    public int PermissionId { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
