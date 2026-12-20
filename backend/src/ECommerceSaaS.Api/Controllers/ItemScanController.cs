using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

/// <summary>
/// Scan to add, for staff: one read that says whether a scanned pack is ours, looks like one of our
/// barcode-less items, or is new (with a draft from the reference list). Saving uses the normal item endpoints.
/// </summary>
[Route("api/items/scan")]
public sealed class ItemScanController : ApiControllerBase
{
    private readonly IItemScanService _scan;

    public ItemScanController(IItemScanService scan) => _scan = scan;

    [HttpGet("{code}")]
    [RequirePermission(PermissionCodes.ItemCreate)]
    public async Task<ActionResult<ApiResponse<ItemScanResponse>>> Scan(string code, CancellationToken ct) =>
        Ok(Success(await _scan.ScanAsync(Tenant, code, ct)));
}
