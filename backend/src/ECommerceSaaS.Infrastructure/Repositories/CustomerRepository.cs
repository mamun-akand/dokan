using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public CustomerRepository(AppDbContext db) => _db = db;

    public async Task<CustomerResponse?> GetAsync(int accountId, int customerId, CancellationToken ct)
    {
        var customer = await Customers(accountId).FirstOrDefaultAsync(c => c.CustomerId == customerId, ct);

        return customer is null ? null : customer with { Addresses = await ListAddressesAsync(accountId, customerId, ct) };
    }

    public async Task<CustomerResponse?> GetByUserAsync(int accountId, int userId, CancellationToken ct)
    {
        if (userId <= 0)
        {
            return null;
        }

        var customer = await Customers(accountId).Where(c => c.UserId == userId).OrderBy(c => c.CustomerId).FirstOrDefaultAsync(ct);

        return customer is null ? null : customer with { Addresses = await ListAddressesAsync(accountId, customer.CustomerId, ct) };
    }

    public async Task<PagedResult<CustomerResponse>> SearchAsync(int accountId, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var rows =
            from c in Customers(accountId)
            where term == null || c.Name.Contains(term) || c.NameBn!.Contains(term) || c.Phone!.Contains(term) || c.Email!.Contains(term) || c.Code.Contains(term)
            orderby c.Name
            select c;

        var total = await rows.CountAsync(ct);
        var items = await rows.Skip(query.Skip).Take(query.SafePageSize).ToListAsync(ct);

        return PagedResult<CustomerResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    public async Task<int> InsertAsync(int accountId, CustomerWrite write, int actingUserId, CancellationToken ct)
    {
        var customer = new Customer
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            UserId = write.UserId,
            Code = write.Code,
            Name = write.Name,
            NameBn = write.NameBn,
            Email = write.Email,
            Phone = write.Phone,
            CustomerType = write.CustomerType,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return customer.CustomerId;
    }

    public async Task<bool> UpdateAsync(int accountId, int customerId, CustomerWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return await (from c in _db.Customers where c.AccountId == accountId && c.CustomerId == customerId && !c.IsDeleted select c)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Name, write.Name)
                .SetProperty(c => c.NameBn, write.NameBn)
                .SetProperty(c => c.Email, write.Email)
                .SetProperty(c => c.Phone, write.Phone)
                .SetProperty(c => c.CustomerType, write.CustomerType)
                .SetProperty(c => c.IsActive, write.IsActive)
                .SetProperty(c => c.UpdatedAt, now)
                .SetProperty(c => c.UpdatedBy, (int?)actingUserId), ct) > 0;
    }

    public async Task<bool> SetEmailInvoicesAsync(int accountId, int customerId, bool enabled, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return await (from c in _db.Customers where c.AccountId == accountId && c.CustomerId == customerId && !c.IsDeleted select c)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.EmailInvoices, enabled)
                .SetProperty(c => c.UpdatedAt, now)
                .SetProperty(c => c.UpdatedBy, (int?)actingUserId), ct) > 0;
    }

    public async Task<IReadOnlyList<AddressResponse>> ListAddressesAsync(int accountId, int customerId, CancellationToken ct) =>
        await Addresses(accountId, customerId).ToListAsync(ct);

    public Task<AddressResponse?> GetAddressAsync(int accountId, int customerId, int addressId, CancellationToken ct) =>
        Addresses(accountId, customerId).FirstOrDefaultAsync(a => a.AddressId == addressId, ct);

    public async Task<int> InsertAddressAsync(int accountId, AddressWrite write, int actingUserId, CancellationToken ct)
    {
        var address = new CustomerAddress
        {
            AccountId = accountId,
            BranchId = 0,
            CustomerId = write.CustomerId,
            Label = write.Label,
            RecipientName = write.RecipientName,
            Phone = write.Phone,
            AddressLine1 = write.AddressLine1,
            AddressLine2 = write.AddressLine2,
            Area = write.Area,
            City = write.City,
            PostalCode = write.PostalCode,
            CountryCode = "BD",
            IsDefaultShipping = write.IsDefaultShipping,
            IsDefaultBilling = write.IsDefaultBilling,
            IsActive = true,
            CreatedBy = actingUserId,
        };

        _db.CustomerAddresses.Add(address);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return address.AddressId;
    }

    public async Task<bool> UpdateAddressAsync(int accountId, int addressId, AddressWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return await (from a in _db.CustomerAddresses where a.AccountId == accountId && a.AddressId == addressId && a.CustomerId == write.CustomerId && !a.IsDeleted select a)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Label, write.Label)
                .SetProperty(a => a.RecipientName, write.RecipientName)
                .SetProperty(a => a.Phone, write.Phone)
                .SetProperty(a => a.AddressLine1, write.AddressLine1)
                .SetProperty(a => a.AddressLine2, write.AddressLine2)
                .SetProperty(a => a.Area, write.Area)
                .SetProperty(a => a.City, write.City)
                .SetProperty(a => a.PostalCode, write.PostalCode)
                .SetProperty(a => a.IsDefaultShipping, write.IsDefaultShipping)
                .SetProperty(a => a.IsDefaultBilling, write.IsDefaultBilling)
                .SetProperty(a => a.UpdatedAt, now)
                .SetProperty(a => a.UpdatedBy, (int?)actingUserId), ct) > 0;
    }

    public async Task<bool> DeleteAddressAsync(int accountId, int customerId, int addressId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return await (from a in _db.CustomerAddresses where a.AccountId == accountId && a.CustomerId == customerId && a.AddressId == addressId && !a.IsDeleted select a)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.IsDeleted, true)
                .SetProperty(a => a.IsDefaultShipping, false)
                .SetProperty(a => a.IsDefaultBilling, false)
                .SetProperty(a => a.UpdatedAt, now)
                .SetProperty(a => a.UpdatedBy, (int?)actingUserId), ct) > 0;
    }

    public async Task ClearDefaultsAsync(int accountId, int customerId, int exceptAddressId, bool shipping, bool billing, CancellationToken ct)
    {
        if (!shipping && !billing)
        {
            return;
        }

        var others =
            from a in _db.CustomerAddresses
            where a.AccountId == accountId && a.CustomerId == customerId && a.AddressId != exceptAddressId && !a.IsDeleted
            select a;

        if (shipping)
        {
            await others.ExecuteUpdateAsync(s => s.SetProperty(a => a.IsDefaultShipping, false), ct);
        }

        if (billing)
        {
            await others.ExecuteUpdateAsync(s => s.SetProperty(a => a.IsDefaultBilling, false), ct);
        }
    }

    private IQueryable<CustomerResponse> Customers(int accountId) =>
        from c in _db.Customers.AsNoTracking()
        where c.AccountId == accountId && !c.IsDeleted
        select new CustomerResponse
        {
            CustomerId = c.CustomerId,
            UserId = c.UserId,
            Code = c.Code,
            Name = c.Name,
            NameBn = c.NameBn,
            Email = c.Email,
            Phone = c.Phone,
            CustomerType = c.CustomerType,
            Balance = c.Balance,
            EmailInvoices = c.EmailInvoices,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
        };

    private IQueryable<AddressResponse> Addresses(int accountId, int customerId) =>
        from a in _db.CustomerAddresses.AsNoTracking()
        where a.AccountId == accountId && a.CustomerId == customerId && !a.IsDeleted
        orderby a.IsDefaultShipping descending, a.AddressId
        select new AddressResponse
        {
            AddressId = a.AddressId,
            Label = a.Label,
            RecipientName = a.RecipientName,
            Phone = a.Phone,
            AddressLine1 = a.AddressLine1,
            AddressLine2 = a.AddressLine2,
            Area = a.Area,
            City = a.City,
            PostalCode = a.PostalCode,
            IsDefaultShipping = a.IsDefaultShipping,
            IsDefaultBilling = a.IsDefaultBilling,
        };
}
