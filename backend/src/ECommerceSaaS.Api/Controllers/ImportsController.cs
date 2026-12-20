using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/imports")]
public sealed class ImportsController : ApiControllerBase
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const long MaxBytes = 10 * 1024 * 1024;

    private readonly IImportService _imports;

    public ImportsController(IImportService imports) => _imports = imports;

    [HttpGet("items/template")]
    [RequirePermission(PermissionCodes.ItemCreate)]
    public async Task<IActionResult> ItemTemplate(CancellationToken ct) =>
        File(await _imports.ItemTemplateAsync(Tenant, ct), Xlsx, "items.xlsx");

    [HttpPost("items")]
    [RequirePermission(PermissionCodes.ItemCreate)]
    [RequestSizeLimit(MaxBytes)]
    public async Task<ActionResult<ApiResponse<ImportResult>>> ImportItems(IFormFile? file, CancellationToken ct)
    {
        await using var stream = Open(file);

        return Ok(Success(await _imports.ImportItemsAsync(Tenant, stream, ct), "Sheet processed"));
    }

    [HttpGet("prices/template")]
    [RequirePermission(PermissionCodes.ItemPrice)]
    public async Task<IActionResult> PriceTemplate(CancellationToken ct) =>
        File(await _imports.PriceTemplateAsync(Tenant, ct), Xlsx, $"prices-{DateTime.UtcNow:yyyy-MM-dd}.xlsx");

    [HttpPost("prices")]
    [RequirePermission(PermissionCodes.ItemPrice)]
    [RequestSizeLimit(MaxBytes)]
    public async Task<ActionResult<ApiResponse<ImportResult>>> ImportPrices(IFormFile? file, CancellationToken ct)
    {
        await using var stream = Open(file);

        return Ok(Success(await _imports.ImportPricesAsync(Tenant, stream, ct), "Prices processed"));
    }

    private static Stream Open(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException("file", "Choose an Excel (.xlsx) file");
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("file", "Only .xlsx files are accepted - save as Excel Workbook");
        }

        return file.OpenReadStream();
    }
}
