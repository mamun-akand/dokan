using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class ProductSourceCache
{
    public int ProductSourceCacheId { get; set; }

    public string BarcodeKey { get; set; } = null!;

    public string Source { get; set; } = null!;

    public bool Found { get; set; }

    public string? Name { get; set; }

    public string? NameLanguage { get; set; }

    public string? Brand { get; set; }

    public string? Quantity { get; set; }

    public string? Category { get; set; }

    public string? ImageUrl { get; set; }

    public DateTime FetchedAt { get; set; }
}
