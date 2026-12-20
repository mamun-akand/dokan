using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

/// <summary>
/// Pictures taken in the app. The phone posts the photo here; the API stores it (Cloudinary) sized and
/// compressed and answers with the address to put on the item. Nothing about the store reaches the phone.
/// </summary>
[Route("api/uploads")]
public sealed class UploadsController : ApiControllerBase
{
    private const long MaxBytes = 15 * 1024 * 1024;

    private static readonly IReadOnlySet<string> Folders = new HashSet<string>(StringComparer.Ordinal) { "items", "categories", "brands", "logo" };

    private readonly IImageStore _images;

    public UploadsController(IImageStore images) => _images = images;

    /// <param name="folder">items (default), categories, brands or logo.</param>
    /// <param name="name">A stable name such as the item code; a second upload with the same name replaces the first.</param>
    [HttpPost("images")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    [RequestSizeLimit(MaxBytes)]
    public async Task<ActionResult<ApiResponse<StoredImage>>> Image(IFormFile? file, [FromQuery] string folder = "items", [FromQuery] string? name = null, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException("file", "Choose a picture");
        }

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("file", "Only pictures (JPG, PNG, WebP) are accepted");
        }

        if (!Folders.Contains(folder))
        {
            throw new ValidationException("folder", "Unknown picture folder");
        }

        var safeName = string.IsNullOrWhiteSpace(name) ? Guid.NewGuid().ToString("N") : new string(name.Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray());
        if (safeName.Length == 0)
        {
            safeName = Guid.NewGuid().ToString("N");
        }

        await using var stream = file.OpenReadStream();
        var stored = await _images.SaveAsync(Tenant.AccountId, folder, safeName, stream, file.ContentType, ct);

        return Ok(Success(stored, "Picture stored"));
    }
}
