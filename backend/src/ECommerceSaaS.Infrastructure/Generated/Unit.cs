using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Unit
{
    public int UnitId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string Name { get; set; } = null!;

    public string ShortName { get; set; } = null!;

    public byte DecimalPlaces { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public string? NameBn { get; set; }

    public string? ShortNameBn { get; set; }
}
