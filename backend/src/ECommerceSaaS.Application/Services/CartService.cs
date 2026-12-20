using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class CartService : ICartService
{
    private readonly ICartRepository _carts;
    private readonly ICustomerService _customers;
    private readonly ICatalogLookupRepository _catalog;
    private readonly IPricingService _pricing;
    private readonly CartPricer _pricer;

    public CartService(ICartRepository carts, ICustomerService customers, ICatalogLookupRepository catalog, IPricingService pricing, CartPricer pricer)
    {
        _carts = carts;
        _customers = customers;
        _catalog = catalog;
        _pricing = pricing;
        _pricer = pricer;
    }

    public async Task<CartResponse> GetAsync(TenantContext tenant, CancellationToken ct)
    {
        var header = await HeaderAsync(tenant, ct);

        return await PricedResponseAsync(tenant, header, ct);
    }

    public async Task<CartResponse> AddAsync(TenantContext tenant, AddCartItemRequest request, CancellationToken ct)
    {
        if (request.Quantity <= 0)
        {
            throw new ValidationException("Quantity must be greater than zero");
        }

        var header = await HeaderAsync(tenant, ct);
        var key = new PriceKey(request.ItemId, request.VariantId);

        var item = (await _catalog.GetSellableAsync(tenant.AccountId, [key], ct)).FirstOrDefault();

        if (item is null || !item.IsActive || !item.IsSellableOnline)
        {
            throw new NotFoundException("Item");
        }

        var price = await _pricing.ResolveAsync(tenant, key.ItemId, key.VariantId, ct) ?? throw new NotFoundException("Item");
        var lines = await _carts.GetLinesAsync(tenant.AccountId, header.CartId, ct);
        var existing = lines.FirstOrDefault(l => l.ItemId == key.ItemId && l.VariantId == key.VariantId);

        if (existing is null)
        {
            await _carts.AddLineAsync(tenant.AccountId, header.CartId, header.BranchId, key.ItemId, key.VariantId, request.Quantity, price.SellingPrice, tenant.UserId, ct);
        }
        else
        {
            await _carts.SetQuantityAsync(tenant.AccountId, header.CartId, existing.CartItemId, existing.Quantity + request.Quantity, tenant.UserId, ct);
        }

        return await PricedResponseAsync(tenant, header, ct);
    }

    public async Task<CartResponse> SetQuantityAsync(TenantContext tenant, int cartItemId, decimal quantity, CancellationToken ct)
    {
        var header = await HeaderAsync(tenant, ct);

        var changed = quantity <= 0
            ? await _carts.RemoveLineAsync(tenant.AccountId, header.CartId, cartItemId, ct)
            : await _carts.SetQuantityAsync(tenant.AccountId, header.CartId, cartItemId, quantity, tenant.UserId, ct);

        if (!changed)
        {
            throw new NotFoundException("Cart item");
        }

        return await PricedResponseAsync(tenant, header, ct);
    }

    public async Task<CartResponse> RemoveAsync(TenantContext tenant, int cartItemId, CancellationToken ct)
    {
        var header = await HeaderAsync(tenant, ct);

        if (!await _carts.RemoveLineAsync(tenant.AccountId, header.CartId, cartItemId, ct))
        {
            throw new NotFoundException("Cart item");
        }

        return await PricedResponseAsync(tenant, header, ct);
    }

    public async Task<CartResponse> ClearAsync(TenantContext tenant, CancellationToken ct)
    {
        var header = await HeaderAsync(tenant, ct);
        await _carts.ClearAsync(tenant.AccountId, header.CartId, ct);
        await _carts.SetCouponAsync(tenant.AccountId, header.CartId, null, ct);

        return await PricedResponseAsync(tenant, header with { CouponCode = null }, ct);
    }

    public async Task<CartResponse> ApplyCouponAsync(TenantContext tenant, string? code, CancellationToken ct)
    {
        var header = await HeaderAsync(tenant, ct);
        var trimmed = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();
        await _carts.SetCouponAsync(tenant.AccountId, header.CartId, trimmed, ct);

        return await PricedResponseAsync(tenant, header with { CouponCode = trimmed }, ct);
    }

    public Task<CartResponse> ValidateAsync(TenantContext tenant, CancellationToken ct) => GetAsync(tenant, ct);

    public async Task<CartResponse> QuoteAsync(TenantContext tenant, QuoteCartRequest request, CancellationToken ct)
    {
        if (tenant.BranchId <= 0)
        {
            throw new ForbiddenException("Choose a branch to shop in");
        }

        var warehouseId = await _catalog.GetDefaultWarehouseIdAsync(tenant.AccountId, tenant.BranchId, ct)
                          ?? throw new ConflictException("This branch has no warehouse to sell from yet");

        var keys = request.Lines.Select(l => new PriceKey(l.ItemId, l.VariantId)).Distinct().ToList();
        var prices = keys.Count == 0 ? new Dictionary<PriceKey, ResolvedPrice>() : await _pricing.ResolveManyAsync(tenant, keys, ct);
        var lines = request.Lines
            .Where(l => l.Quantity > 0)
            .Select((l, i) => new CartLine(i + 1, l.ItemId, l.VariantId, l.Quantity, prices.GetValueOrDefault(new PriceKey(l.ItemId, l.VariantId))?.SellingPrice ?? 0m))
            .ToList();

        var header = new CartHeader(0, 0, tenant.BranchId, warehouseId, Clean(request.CouponCode));
        var priced = await _pricer.PriceAsync(tenant, header, lines, ct);

        return CartPricer.ToResponse(priced) with { CanCheckout = !tenant.IsGuest && !priced.Blocked && lines.Count > 0 };
    }

    public async Task<CartResponse> MergeAsync(TenantContext tenant, MergeCartRequest request, CancellationToken ct)
    {
        foreach (var line in request.Lines.Where(l => l.Quantity > 0))
        {
            try
            {
                await AddAsync(tenant, new AddCartItemRequest { ItemId = line.ItemId, VariantId = line.VariantId, Quantity = line.Quantity }, ct);
            }
            catch (NotFoundException)
            {
            }
        }

        return await GetAsync(tenant, ct);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal async Task<CartHeader> HeaderAsync(TenantContext tenant, CancellationToken ct)
    {
        if (tenant.BranchId <= 0)
        {
            throw new ForbiddenException("Choose a branch to shop in");
        }

        var customer = await _customers.MeAsync(tenant, ct);
        var warehouseId = await _catalog.GetDefaultWarehouseIdAsync(tenant.AccountId, tenant.BranchId, ct)
                          ?? throw new ConflictException("This branch has no warehouse to sell from yet");

        var header = await _carts.GetActiveAsync(tenant.AccountId, customer.CustomerId, ct);

        if (header is null)
        {
            var id = await _carts.CreateAsync(tenant.AccountId, customer.CustomerId, tenant.BranchId, warehouseId, tenant.UserId, ct);

            return new CartHeader(id, customer.CustomerId, tenant.BranchId, warehouseId, null);
        }

        if (header.BranchId != tenant.BranchId || header.WarehouseId != warehouseId)
        {
            await _carts.MoveToBranchAsync(tenant.AccountId, header.CartId, tenant.BranchId, warehouseId, ct);
            header = header with { BranchId = tenant.BranchId, WarehouseId = warehouseId };
        }

        return header;
    }

    internal async Task<PricedCart> PriceAsync(TenantContext tenant, CartHeader header, CancellationToken ct)
    {
        var lines = await _carts.GetLinesAsync(tenant.AccountId, header.CartId, ct);

        return await _pricer.PriceAsync(tenant, header, lines, ct);
    }

    private async Task<CartResponse> PricedResponseAsync(TenantContext tenant, CartHeader header, CancellationToken ct) =>
        CartPricer.ToResponse(await PriceAsync(tenant, header, ct));
}
