using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

/// <summary>
/// Checks an item against every source before (or after) it is saved: the reference list, other Dokan
/// shops, the free product databases. Read-only - it says what looks wrong and what to use instead; the
/// item is saved through the normal item endpoints.
/// </summary>
[Route("api/items")]
public sealed class ItemCheckController : ApiControllerBase
{
    private readonly IItemCheckService _check;
    private readonly IProductImageImporter _images;

    public ItemCheckController(IItemCheckService check, IProductImageImporter images)
    {
        _check = check;
        _images = images;
    }

    [HttpPost("check")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<ProductCheckResponse>>> Check(ItemCheckRequest request, CancellationToken ct) =>
        Ok(Success(await _check.CheckAsync(Tenant, request, ct)));

    /// <summary>"Use this picture": a picture a product database has for the pack, copied into the shop's own
    /// picture store. Answers with the address to put on the item.</summary>
    [HttpPost("check/picture")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<SourcePictureResponse>>> Picture(SourcePictureRequest request, CancellationToken ct) =>
        Ok(Success(new SourcePictureResponse(await _images.ImportAsync(Tenant.AccountId, request.Url, request.Name, ct)), "Picture stored"));
}

public sealed record SourcePictureRequest(string Url, string? Name);

public sealed record SourcePictureResponse(string Url);
