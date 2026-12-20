using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class NumberSeries
{
    public int NumberSeriesId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string SeriesCode { get; set; } = null!;

    public string? Prefix { get; set; }

    public string? Suffix { get; set; }

    public long NextNumber { get; set; }

    public byte PaddingLength { get; set; }

    public byte ResetPeriod { get; set; }

    public DateTime? LastResetAt { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
