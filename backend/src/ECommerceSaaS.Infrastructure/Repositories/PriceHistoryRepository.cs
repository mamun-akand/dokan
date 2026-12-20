using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class PriceHistoryRepository : IPriceHistoryRepository
{
    private readonly AppDbContext _db;

    public PriceHistoryRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(int accountId, PriceHistoryWrite write, int actingUserId, CancellationToken ct)
    {
        _db.ItemPriceHistories.Add(new ItemPriceHistory
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            ItemId = write.ItemId,
            VariantId = write.VariantId,
            OldSellingPrice = write.OldSellingPrice,
            NewSellingPrice = write.NewSellingPrice,
            OldMrp = write.OldMrp,
            NewMrp = write.NewMrp,
            OldPurchasePrice = write.OldPurchasePrice,
            NewPurchasePrice = write.NewPurchasePrice,
            Source = write.Source,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = actingUserId,
        });

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<PriceHistoryResponse>> ListAsync(int accountId, int itemId, int take, CancellationToken ct)
    {
        var query =
            from h in _db.ItemPriceHistories.AsNoTracking()
            where h.AccountId == accountId && h.ItemId == itemId
            orderby h.ChangedAt descending, h.PriceHistoryId descending
            select new PriceHistoryResponse
            {
                PriceHistoryId = h.PriceHistoryId,
                BranchId = h.BranchId,
                VariantId = h.VariantId,
                OldSellingPrice = h.OldSellingPrice,
                NewSellingPrice = h.NewSellingPrice,
                OldMrp = h.OldMrp,
                NewMrp = h.NewMrp,
                OldPurchasePrice = h.OldPurchasePrice,
                NewPurchasePrice = h.NewPurchasePrice,
                Source = h.Source,
                ChangedAt = h.ChangedAt,
                ChangedBy = h.ChangedBy,
            };

        return await query.Take(take).ToListAsync(ct);
    }
}
