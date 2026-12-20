using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Role
{
    public int RoleId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string RoleCode { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsSystemRole { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public string? NameBn { get; set; }
}
