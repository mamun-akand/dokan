using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventory;
    private readonly IStockRepository _stock;
    private readonly IWarehouseRepository _warehouses;
    private readonly ICatalogLookupRepository _catalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(IInventoryRepository inventory, IStockRepository stock, IWarehouseRepository warehouses, ICatalogLookupRepository catalog, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<InventoryService> logger)
    {
        _inventory = inventory;
        _stock = stock;
        _warehouses = warehouses;
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PostedInventory> PostAsync(TenantContext tenant, InventoryHeaderWrite header, IReadOnlyList<InventoryLine> lines, CancellationToken ct)
    {
        if (lines.Count == 0)
        {
            throw new ValidationException("At least one line is required");
        }

        var direction = InventoryTransactionType.DirectionOf(header.TransactionType);
        var headerId = await _inventory.InsertHeaderAsync(tenant.AccountId, header, DocumentStatus.Posted, tenant.UserId, ct);

        var ordered = lines.OrderBy(l => l.ItemId).ThenBy(l => l.VariantId).ToList();
        var posted = new List<PostedInventoryLine>(ordered.Count);

        foreach (var line in ordered)
        {
            var balance = await _stock.ApplyDeltaAsync(tenant.AccountId, header.BranchId, header.WarehouseId, line.ItemId, line.VariantId, direction * line.Quantity, direction > 0 ? line.Rate : null, tenant.UserId, ct);

            if (balance is null)
            {
                throw new ConflictException($"Insufficient stock for item {line.ItemId}" + (line.VariantId > 0 ? $" (variant {line.VariantId})" : string.Empty));
            }

            posted.Add(new PostedInventoryLine(line.ItemId, line.VariantId, line.Quantity, balance.Value));
        }

        await _inventory.InsertRowsAsync(tenant.AccountId, headerId, header.BranchId, header.WarehouseId, posted, ordered, direction, tenant.UserId, ct);
        await _inventory.MarkPostedAsync(tenant.AccountId, headerId, ordered.Sum(l => l.Quantity), Money.Round(ordered.Sum(l => l.Quantity * l.Rate)), tenant.UserId, ct);

        _logger.LogInformation("Inventory {HeaderId} ({Type}) posted on warehouse {WarehouseId} with {Lines} lines", headerId, InventoryTransactionType.ToName(header.TransactionType), header.WarehouseId, posted.Count);

        return new PostedInventory(headerId, posted);
    }

    public async Task<InventoryHeaderResponse> OpeningStockAsync(TenantContext tenant, OpeningStockRequest request, CancellationToken ct)
    {
        var warehouse = await UsableWarehouseAsync(tenant, request.WarehouseId, ct);
        var lines = await ToLinesAsync(tenant, request.Lines, requireRate: true, ct);

        var already = await _inventory.ItemsWithOpeningStockAsync(tenant.AccountId, request.WarehouseId, lines.Select(l => l.ItemId).Distinct().ToList(), ct);

        if (already.Count > 0)
        {
            throw new ConflictException($"Opening stock already posted for item {already.First()} in this warehouse - use an adjustment");
        }

        var header = new InventoryHeaderWrite
        {
            BranchId = warehouse.BranchId,
            WarehouseId = request.WarehouseId,
            TransactionType = InventoryTransactionType.OpeningStock,
            ReferenceNo = Clean(request.ReferenceNo),
            Remarks = Clean(request.Remarks),
        };

        return await PostDocumentAsync(tenant, header, lines, ct);
    }

    public async Task<InventoryHeaderResponse> AdjustAsync(TenantContext tenant, AdjustmentRequest request, CancellationToken ct)
    {
        var warehouse = await UsableWarehouseAsync(tenant, request.WarehouseId, ct);
        var lines = await ToLinesAsync(tenant, request.Lines, requireRate: false, ct);

        var header = new InventoryHeaderWrite
        {
            BranchId = warehouse.BranchId,
            WarehouseId = request.WarehouseId,
            TransactionType = request.IsIncrease ? InventoryTransactionType.AdjustmentPositive : InventoryTransactionType.AdjustmentNegative,
            Reason = RequiredReason(request.Reason),
            Remarks = Clean(request.Remarks),
        };

        return await PostDocumentAsync(tenant, header, lines, ct);
    }

    public async Task<InventoryHeaderResponse> DamageAsync(TenantContext tenant, DamageRequest request, CancellationToken ct)
    {
        var warehouse = await UsableWarehouseAsync(tenant, request.WarehouseId, ct);
        var lines = await ToLinesAsync(tenant, request.Lines, requireRate: false, ct);

        var header = new InventoryHeaderWrite
        {
            BranchId = warehouse.BranchId,
            WarehouseId = request.WarehouseId,
            TransactionType = InventoryTransactionType.DamageLoss,
            Reason = RequiredReason(request.Reason),
            Remarks = Clean(request.Remarks),
        };

        return await PostDocumentAsync(tenant, header, lines, ct);
    }

    public async Task<InventoryHeaderResponse> TransferAsync(TenantContext tenant, TransferRequest request, CancellationToken ct)
    {
        if (request.FromWarehouseId == request.ToWarehouseId)
        {
            throw new ValidationException("Source and destination warehouses must differ");
        }

        var source = await UsableWarehouseAsync(tenant, request.FromWarehouseId, ct);
        var destination = await UsableWarehouseAsync(tenant, request.ToWarehouseId, ct);
        var lines = await ToLinesAsync(tenant, request.Lines, requireRate: false, ct);
        var remarks = Clean(request.Remarks);

        await using var scope = await _unitOfWork.BeginAsync(ct);

        var outward = await PostAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = source.BranchId,
            WarehouseId = source.WarehouseId,
            TransactionType = InventoryTransactionType.TransferOut,
            Remarks = remarks,
        }, lines, ct);

        var inward = await PostAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = destination.BranchId,
            WarehouseId = destination.WarehouseId,
            TransactionType = InventoryTransactionType.TransferIn,
            Remarks = remarks,
        }, lines, ct);

        await _inventory.LinkCounterAsync(tenant.AccountId, outward.HeaderId, inward.HeaderId, ct);
        await _inventory.LinkCounterAsync(tenant.AccountId, inward.HeaderId, outward.HeaderId, ct);
        await scope.CommitAsync(ct);

        return await GetAsync(tenant, outward.HeaderId, ct);
    }

    public async Task<InventoryHeaderResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var header = await _inventory.GetAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Inventory document");

        if (!tenant.CanAccessBranch(header.BranchId))
        {
            throw new NotFoundException("Inventory document");
        }

        return header;
    }

    public Task<PagedResult<InventoryHeaderResponse>> SearchAsync(TenantContext tenant, InventoryFilter filter, PageQuery query, CancellationToken ct) =>
        _inventory.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, filter, query, ct);

    private async Task<InventoryHeaderResponse> PostDocumentAsync(TenantContext tenant, InventoryHeaderWrite header, IReadOnlyList<InventoryLine> lines, CancellationToken ct)
    {
        await using var scope = await _unitOfWork.BeginAsync(ct);
        var posted = await PostAsync(tenant, header, lines, ct);
        await scope.CommitAsync(ct);

        return await GetAsync(tenant, posted.HeaderId, ct);
    }

    private async Task<Application.DTOs.Warehouses.WarehouseResponse> UsableWarehouseAsync(TenantContext tenant, int warehouseId, CancellationToken ct)
    {
        var warehouse = await _warehouses.GetAsync(tenant.AccountId, warehouseId, ct) ?? throw new NotFoundException("Warehouse");

        if (!tenant.CanAccessBranch(warehouse.BranchId))
        {
            throw new ForbiddenException("You do not have access to this warehouse's branch");
        }

        return warehouse;
    }

    private async Task<IReadOnlyList<InventoryLine>> ToLinesAsync(TenantContext tenant, IReadOnlyList<InventoryLineRequest> requested, bool requireRate, CancellationToken ct)
    {
        if (requested.Count == 0)
        {
            throw new ValidationException("At least one line is required");
        }

        if (requested.Any(l => l.Quantity <= 0))
        {
            throw new ValidationException("Quantity must be greater than zero on every line");
        }

        if (requested.Any(l => l.Rate is < 0))
        {
            throw new ValidationException("Rate cannot be negative");
        }

        var keys = requested.Select(l => new PriceKey(l.ItemId, l.VariantId)).Distinct().ToList();

        if (keys.Count != requested.Count)
        {
            throw new ValidationException("The same item appears more than once");
        }

        var known = await _catalog.GetSellableAsync(tenant.AccountId, keys, ct);
        var missing = keys.FirstOrDefault(k => !known.Any(i => i.ItemId == k.ItemId && i.VariantId == k.VariantId));

        if (missing != default)
        {
            throw new NotFoundException($"Item {missing.ItemId}" + (missing.VariantId > 0 ? $" variant {missing.VariantId}" : string.Empty));
        }

        if (requireRate && requested.Any(l => l.Rate is null))
        {
            throw new ValidationException("A cost rate is required on every line");
        }

        return requested.Select(l => new InventoryLine(l.ItemId, l.VariantId, l.Quantity, Money.Rate(l.Rate ?? 0m))).ToList();
    }

    private static string RequiredReason(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? throw new ValidationException("A reason is required") : reason.Trim();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class StockService : IStockService
{
    private readonly IStockRepository _stock;

    public StockService(IStockRepository stock) => _stock = stock;

    public Task<PagedResult<StockResponse>> SearchAsync(TenantContext tenant, int? warehouseId, int? itemId, PageQuery query, CancellationToken ct) =>
        _stock.SearchAsync(tenant.AccountId, Scope(tenant), warehouseId, itemId, lowOnly: false, query, ct);

    public Task<IReadOnlyList<StockResponse>> ForItemAsync(TenantContext tenant, int itemId, CancellationToken ct) =>
        _stock.ForItemAsync(tenant.AccountId, Scope(tenant), itemId, ct);

    public Task<PagedResult<StockResponse>> LowAsync(TenantContext tenant, int? warehouseId, PageQuery query, CancellationToken ct) =>
        _stock.SearchAsync(tenant.AccountId, Scope(tenant), warehouseId, null, lowOnly: true, query, ct);

    public Task<PagedResult<StockMovementResponse>> HistoryAsync(TenantContext tenant, int itemId, int? warehouseId, PageQuery query, CancellationToken ct) =>
        _stock.HistoryAsync(tenant.AccountId, Scope(tenant), itemId, warehouseId, query, ct);

    private static IReadOnlySet<int>? Scope(TenantContext tenant) => tenant.HasAllBranches ? null : tenant.AllowedBranchIds;
}
