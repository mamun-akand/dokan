using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _suppliers;

    public SupplierService(ISupplierRepository suppliers) => _suppliers = suppliers;

    public Task<PagedResult<SupplierResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct) =>
        _suppliers.SearchAsync(tenant.AccountId, query, ct);

    public async Task<SupplierResponse> GetAsync(TenantContext tenant, int supplierId, CancellationToken ct) =>
        await _suppliers.GetAsync(tenant.AccountId, supplierId, ct) ?? throw new NotFoundException("Supplier");

    public async Task<SupplierResponse> CreateAsync(TenantContext tenant, SaveSupplierRequest request, CancellationToken ct)
    {
        var write = ToWrite(request);

        if (await _suppliers.CodeExistsAsync(tenant.AccountId, write.Code, null, ct))
        {
            throw new ConflictException($"Supplier code '{write.Code}' is already used");
        }

        var id = await _suppliers.InsertAsync(tenant.AccountId, write, tenant.UserId, ct);

        return await GetAsync(tenant, id, ct);
    }

    public async Task<SupplierResponse> UpdateAsync(TenantContext tenant, int supplierId, SaveSupplierRequest request, CancellationToken ct)
    {
        var write = ToWrite(request);

        if (await _suppliers.CodeExistsAsync(tenant.AccountId, write.Code, supplierId, ct))
        {
            throw new ConflictException($"Supplier code '{write.Code}' is already used");
        }

        if (!await _suppliers.UpdateAsync(tenant.AccountId, supplierId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Supplier");
        }

        return await GetAsync(tenant, supplierId, ct);
    }

    private static SupplierWrite ToWrite(SaveSupplierRequest r) => new()
    {
        Code = r.Code.Trim().ToUpperInvariant(),
        Name = r.Name.Trim(),
        NameBn = Clean(r.NameBn),
        ContactName = Clean(r.ContactName),
        Phone = Clean(r.Phone),
        Email = Clean(r.Email)?.ToLowerInvariant(),
        Address = Clean(r.Address),
        IsActive = r.IsActive,
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class PurchaseService : IPurchaseService
{
    private readonly IPurchaseRepository _purchases;
    private readonly ISupplierRepository _suppliers;
    private readonly IWarehouseRepository _warehouses;
    private readonly ICatalogLookupRepository _catalog;
    private readonly INumberSeriesRepository _numbers;
    private readonly IInventoryService _inventory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public PurchaseService(IPurchaseRepository purchases, ISupplierRepository suppliers, IWarehouseRepository warehouses, ICatalogLookupRepository catalog, INumberSeriesRepository numbers, IInventoryService inventory, IUnitOfWork unitOfWork, TimeProvider clock)
    {
        _purchases = purchases;
        _suppliers = suppliers;
        _warehouses = warehouses;
        _catalog = catalog;
        _numbers = numbers;
        _inventory = inventory;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<PurchaseResponse> CreateAsync(TenantContext tenant, CreatePurchaseRequest request, CancellationToken ct)
    {
        var warehouse = await _warehouses.GetAsync(tenant.AccountId, request.WarehouseId, ct) ?? throw new NotFoundException("Warehouse");

        if (!tenant.CanAccessBranch(warehouse.BranchId))
        {
            throw new ForbiddenException("You do not have access to this warehouse's branch");
        }

        _ = await _suppliers.GetAsync(tenant.AccountId, request.SupplierId, ct) ?? throw new NotFoundException("Supplier");

        if (request.Lines.Count == 0 || request.Lines.Any(l => l.Quantity <= 0 || l.Rate < 0 || l.DiscountAmount < 0))
        {
            throw new ValidationException("Every line needs a positive quantity and non-negative rate and discount");
        }

        var keys = request.Lines.Select(l => new PriceKey(l.ItemId, l.VariantId)).Distinct().ToList();
        var items = await _catalog.GetSellableAsync(tenant.AccountId, keys, ct);
        var taxByKey = items.ToDictionary(i => new PriceKey(i.ItemId, i.VariantId), i => i.TaxPercentage);

        var rows = new List<PurchaseRowWrite>(request.Lines.Count);

        foreach (var line in request.Lines)
        {
            if (!taxByKey.TryGetValue(new PriceKey(line.ItemId, line.VariantId), out var taxPercentage))
            {
                throw new NotFoundException($"Item {line.ItemId}");
            }

            var rate = Money.Rate(line.Rate);
            var amount = Money.Round(line.Quantity * rate);
            var discount = Money.Round(Math.Min(line.DiscountAmount, amount));
            var tax = Money.Tax(amount - discount, taxPercentage);

            rows.Add(new PurchaseRowWrite(line.ItemId, line.VariantId, line.Quantity, rate, discount, taxPercentage, tax, amount - discount + tax));
        }

        var subTotal = rows.Sum(r => Money.Round(r.Quantity * r.Rate));
        var discountTotal = rows.Sum(r => r.DiscountAmount);
        var taxTotal = rows.Sum(r => r.TaxAmount);

        await using var scope = await _unitOfWork.BeginAsync(ct);

        var header = new PurchaseHeaderWrite
        {
            BranchId = warehouse.BranchId,
            WarehouseId = warehouse.WarehouseId,
            SupplierId = request.SupplierId,
            PurchaseNo = await _numbers.NextAsync(tenant.AccountId, warehouse.BranchId, SeriesCodes.Purchase, ct),
            PurchaseDate = request.PurchaseDate ?? _clock.GetUtcNow().UtcDateTime,
            SupplierInvoiceNo = string.IsNullOrWhiteSpace(request.SupplierInvoiceNo) ? null : request.SupplierInvoiceNo.Trim(),
            SubTotal = subTotal,
            DiscountAmount = discountTotal,
            TaxAmount = taxTotal,
            TotalAmount = subTotal - discountTotal + taxTotal,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
        };

        var headerId = await _purchases.InsertAsync(tenant.AccountId, header, rows, DocumentStatus.Draft, tenant.UserId, ct);

        if (request.Post)
        {
            await PostInsideAsync(tenant, headerId, header.BranchId, header.WarehouseId, rows, ct);
        }

        await scope.CommitAsync(ct);

        return await GetAsync(tenant, headerId, ct);
    }

    public async Task<PurchaseResponse> PostAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var state = await _purchases.GetStateAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Purchase");

        if (!tenant.CanAccessBranch(state.BranchId))
        {
            throw new NotFoundException("Purchase");
        }

        if (state.Status != DocumentStatus.Draft)
        {
            throw new ConflictException("Only a draft purchase can be posted");
        }

        var rows = await _purchases.GetRowsAsync(tenant.AccountId, headerId, ct);

        await using var scope = await _unitOfWork.BeginAsync(ct);
        await PostInsideAsync(tenant, headerId, state.BranchId, state.WarehouseId, rows, ct);
        await scope.CommitAsync(ct);

        return await GetAsync(tenant, headerId, ct);
    }

    public async Task<PurchaseResponse> GetAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var purchase = await _purchases.GetAsync(tenant.AccountId, headerId, ct) ?? throw new NotFoundException("Purchase");

        return tenant.CanAccessBranch(purchase.BranchId) ? purchase : throw new NotFoundException("Purchase");
    }

    public Task<PagedResult<PurchaseResponse>> SearchAsync(TenantContext tenant, int? supplierId, DateTime? from, DateTime? to, PageQuery query, CancellationToken ct) =>
        _purchases.SearchAsync(tenant.AccountId, tenant.HasAllBranches ? null : tenant.AllowedBranchIds, supplierId, from, to, query, ct);

    private async Task PostInsideAsync(TenantContext tenant, int headerId, int branchId, int warehouseId, IReadOnlyList<PurchaseRowWrite> rows, CancellationToken ct)
    {
        var lines = rows.Select(r => new InventoryLine(r.ItemId, r.VariantId, r.Quantity, r.Rate)).ToList();

        var posted = await _inventory.PostAsync(tenant, new InventoryHeaderWrite
        {
            BranchId = branchId,
            WarehouseId = warehouseId,
            TransactionType = InventoryTransactionType.Purchase,
            SourceDocumentType = "Purchase",
            SourceHeaderId = headerId,
        }, lines, ct);

        await _purchases.MarkPostedAsync(tenant.AccountId, headerId, posted.HeaderId, tenant.UserId, ct);
    }
}
