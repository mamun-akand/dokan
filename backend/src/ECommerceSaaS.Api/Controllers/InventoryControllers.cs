using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/inventory")]
public sealed class InventoryController : ApiControllerBase
{
    private readonly IInventoryService _inventory;

    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet]
    [RequirePermission(CommercePermissions.InventoryRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<InventoryHeaderResponse>>>> Search([FromQuery] InventoryFilter filter, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _inventory.SearchAsync(Tenant, filter, query, ct)));

    [HttpGet("{headerId:int}")]
    [RequirePermission(CommercePermissions.InventoryRead)]
    public async Task<ActionResult<ApiResponse<InventoryHeaderResponse>>> Get(int headerId, CancellationToken ct) =>
        Ok(Success(await _inventory.GetAsync(Tenant, headerId, ct)));

    [HttpPost("opening-stock")]
    [RequirePermission(CommercePermissions.InventoryPost)]
    public async Task<ActionResult<ApiResponse<InventoryHeaderResponse>>> OpeningStock(OpeningStockRequest request, CancellationToken ct) =>
        Ok(Success(await _inventory.OpeningStockAsync(Tenant, request, ct), "Opening stock posted"));

    [HttpPost("adjustment")]
    [RequirePermission(CommercePermissions.InventoryAdjust)]
    public async Task<ActionResult<ApiResponse<InventoryHeaderResponse>>> Adjust(AdjustmentRequest request, CancellationToken ct) =>
        Ok(Success(await _inventory.AdjustAsync(Tenant, request, ct), "Adjustment posted"));

    [HttpPost("damage")]
    [RequirePermission(CommercePermissions.InventoryPost)]
    public async Task<ActionResult<ApiResponse<InventoryHeaderResponse>>> Damage(DamageRequest request, CancellationToken ct) =>
        Ok(Success(await _inventory.DamageAsync(Tenant, request, ct), "Damage posted"));

    [HttpPost("transfer")]
    [RequirePermission(CommercePermissions.InventoryPost)]
    public async Task<ActionResult<ApiResponse<InventoryHeaderResponse>>> Transfer(TransferRequest request, CancellationToken ct) =>
        Ok(Success(await _inventory.TransferAsync(Tenant, request, ct), "Transfer posted"));
}

[Route("api/stock")]
public sealed class StockController : ApiControllerBase
{
    private readonly IStockService _stock;

    public StockController(IStockService stock) => _stock = stock;

    [HttpGet]
    [RequirePermission(CommercePermissions.StockRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<StockResponse>>>> Search([FromQuery] int? warehouseId, [FromQuery] int? itemId, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _stock.SearchAsync(Tenant, warehouseId, itemId, query, ct)));

    [HttpGet("item/{itemId:int}")]
    [RequirePermission(CommercePermissions.StockRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockResponse>>>> ForItem(int itemId, CancellationToken ct) =>
        Ok(Success(await _stock.ForItemAsync(Tenant, itemId, ct)));

    [HttpGet("low")]
    [RequirePermission(CommercePermissions.StockRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<StockResponse>>>> Low([FromQuery] int? warehouseId, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _stock.LowAsync(Tenant, warehouseId, query, ct)));

    [HttpGet("history/{itemId:int}")]
    [RequirePermission(CommercePermissions.InventoryRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<StockMovementResponse>>>> History(int itemId, [FromQuery] int? warehouseId, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _stock.HistoryAsync(Tenant, itemId, warehouseId, query, ct)));
}

[Route("api/suppliers")]
public sealed class SuppliersController : ApiControllerBase
{
    private readonly ISupplierService _suppliers;

    public SuppliersController(ISupplierService suppliers) => _suppliers = suppliers;

    [HttpGet]
    [RequirePermission(CommercePermissions.SupplierRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierResponse>>>> Search([FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _suppliers.SearchAsync(Tenant, query, ct)));

    [HttpGet("{supplierId:int}")]
    [RequirePermission(CommercePermissions.SupplierRead)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Get(int supplierId, CancellationToken ct) =>
        Ok(Success(await _suppliers.GetAsync(Tenant, supplierId, ct)));

    [HttpPost]
    [RequirePermission(CommercePermissions.SupplierManage)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Create(SaveSupplierRequest request, CancellationToken ct)
    {
        var supplier = await _suppliers.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { supplierId = supplier.SupplierId }, Success(supplier, "Supplier created"));
    }

    [HttpPut("{supplierId:int}")]
    [RequirePermission(CommercePermissions.SupplierManage)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Update(int supplierId, SaveSupplierRequest request, CancellationToken ct) =>
        Ok(Success(await _suppliers.UpdateAsync(Tenant, supplierId, request, ct), "Supplier updated"));
}

[Route("api/purchases")]
public sealed class PurchasesController : ApiControllerBase
{
    private readonly IPurchaseService _purchases;

    public PurchasesController(IPurchaseService purchases) => _purchases = purchases;

    [HttpGet]
    [RequirePermission(CommercePermissions.PurchaseRead)]
    public async Task<ActionResult<ApiResponse<PagedResult<PurchaseResponse>>>> Search([FromQuery] int? supplierId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] PageQuery query, CancellationToken ct) =>
        Ok(Success(await _purchases.SearchAsync(Tenant, supplierId, from, to, query, ct)));

    [HttpGet("{headerId:int}")]
    [RequirePermission(CommercePermissions.PurchaseRead)]
    public async Task<ActionResult<ApiResponse<PurchaseResponse>>> Get(int headerId, CancellationToken ct) =>
        Ok(Success(await _purchases.GetAsync(Tenant, headerId, ct)));

    [HttpPost]
    [RequirePermission(CommercePermissions.PurchaseCreate)]
    public async Task<ActionResult<ApiResponse<PurchaseResponse>>> Create(CreatePurchaseRequest request, CancellationToken ct)
    {
        var purchase = await _purchases.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { headerId = purchase.HeaderId }, Success(purchase, "Purchase recorded"));
    }

    [HttpPost("{headerId:int}/post")]
    [RequirePermission(CommercePermissions.PurchasePost)]
    public async Task<ActionResult<ApiResponse<PurchaseResponse>>> Post(int headerId, CancellationToken ct) =>
        Ok(Success(await _purchases.PostAsync(Tenant, headerId, ct), "Purchase posted to stock"));
}
