using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class ItemReference
{
    public int ItemReferenceId { get; set; }

    public string Source { get; set; } = null!;

    public int SourceItemId { get; set; }

    public string ItemName { get; set; } = null!;

    public string? ItemCode { get; set; }

    public string? Barcode { get; set; }

    public string? BarcodeKey { get; set; }

    public string? PrintedItemCode { get; set; }

    public string? CategoryName { get; set; }

    public string? SubCategoryName { get; set; }

    public string? MinorCategoryName { get; set; }

    public string? UomName { get; set; }

    public decimal? Mrp { get; set; }

    public bool IsActive { get; set; }

    public DateTime? SourceUpdatedAt { get; set; }

    public string? AiNameEn { get; set; }

    public string? AiNameBn { get; set; }

    public DateTime? AiCheckedAt { get; set; }

    public DateTime ImportedAt { get; set; }
}
