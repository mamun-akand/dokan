using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUserRepository _users;
    private readonly INumberSeriesRepository _numbers;

    public CustomerService(ICustomerRepository customers, IUserRepository users, INumberSeriesRepository numbers)
    {
        _customers = customers;
        _users = users;
        _numbers = numbers;
    }

    public async Task<CustomerResponse> MeAsync(TenantContext tenant, CancellationToken ct)
    {
        var existing = await _customers.GetByUserAsync(tenant.AccountId, tenant.UserId, ct);

        if (existing is not null)
        {
            return existing;
        }

        var user = await _users.GetAsync(tenant.AccountId, tenant.UserId, ct) ?? throw new UnauthorizedException("Session is no longer valid");

        var write = new CustomerWrite
        {
            BranchId = tenant.BranchId,
            UserId = tenant.UserId,
            Code = await _numbers.NextAsync(tenant.AccountId, 0, SeriesCodes.Customer, ct),
            Name = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
        };

        var id = await _customers.InsertAsync(tenant.AccountId, write, tenant.UserId, ct);

        return (await _customers.GetAsync(tenant.AccountId, id, ct))!;
    }

    public async Task<CustomerResponse> UpdateMeAsync(TenantContext tenant, SaveCustomerRequest request, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);
        var write = ToWrite(request, me) with { CustomerType = me.CustomerType, IsActive = true };
        await _customers.UpdateAsync(tenant.AccountId, me.CustomerId, write, tenant.UserId, ct);

        return (await _customers.GetAsync(tenant.AccountId, me.CustomerId, ct))!;
    }

    public async Task<CustomerResponse> SetEmailInvoicesAsync(TenantContext tenant, bool enabled, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);

        if (enabled && string.IsNullOrWhiteSpace(me.Email))
        {
            var user = await _users.GetAsync(tenant.AccountId, tenant.UserId, ct);

            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                throw new ValidationException("email", "Add an email to your account to receive invoices");
            }

            await _customers.UpdateAsync(tenant.AccountId, me.CustomerId, ToWrite(new SaveCustomerRequest { Name = me.Name, NameBn = me.NameBn, Email = user.Email, Phone = me.Phone }, me) with { CustomerType = me.CustomerType, IsActive = true }, tenant.UserId, ct);
        }

        await _customers.SetEmailInvoicesAsync(tenant.AccountId, me.CustomerId, enabled, tenant.UserId, ct);

        return (await _customers.GetAsync(tenant.AccountId, me.CustomerId, ct))!;
    }

    public async Task<IReadOnlyList<AddressResponse>> MyAddressesAsync(TenantContext tenant, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);

        return await _customers.ListAddressesAsync(tenant.AccountId, me.CustomerId, ct);
    }

    public async Task<AddressResponse> AddMyAddressAsync(TenantContext tenant, SaveAddressRequest request, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);

        return await AddAddressAsync(tenant, me, request, ct);
    }

    internal async Task<AddressResponse> AddAddressAsync(TenantContext tenant, CustomerResponse customer, SaveAddressRequest request, CancellationToken ct)
    {
        var write = ToAddress(customer, request);
        var first = (await _customers.ListAddressesAsync(tenant.AccountId, customer.CustomerId, ct)).Count == 0;
        write = write with { IsDefaultShipping = write.IsDefaultShipping || first, IsDefaultBilling = write.IsDefaultBilling || first };

        var id = await _customers.InsertAddressAsync(tenant.AccountId, write, tenant.UserId, ct);
        await _customers.ClearDefaultsAsync(tenant.AccountId, customer.CustomerId, id, write.IsDefaultShipping, write.IsDefaultBilling, ct);

        return (await _customers.GetAddressAsync(tenant.AccountId, customer.CustomerId, id, ct))!;
    }

    public async Task<AddressResponse> UpdateMyAddressAsync(TenantContext tenant, int addressId, SaveAddressRequest request, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);
        _ = await _customers.GetAddressAsync(tenant.AccountId, me.CustomerId, addressId, ct) ?? throw new NotFoundException("Address");

        var write = ToAddress(me, request);
        await _customers.UpdateAddressAsync(tenant.AccountId, addressId, write, tenant.UserId, ct);
        await _customers.ClearDefaultsAsync(tenant.AccountId, me.CustomerId, addressId, write.IsDefaultShipping, write.IsDefaultBilling, ct);

        return (await _customers.GetAddressAsync(tenant.AccountId, me.CustomerId, addressId, ct))!;
    }

    public async Task DeleteMyAddressAsync(TenantContext tenant, int addressId, CancellationToken ct)
    {
        var me = await MeAsync(tenant, ct);

        if (!await _customers.DeleteAddressAsync(tenant.AccountId, me.CustomerId, addressId, tenant.UserId, ct))
        {
            throw new NotFoundException("Address");
        }
    }

    public Task<PagedResult<CustomerResponse>> SearchAsync(TenantContext tenant, PageQuery query, CancellationToken ct) =>
        _customers.SearchAsync(tenant.AccountId, query, ct);

    public async Task<CustomerResponse> GetAsync(TenantContext tenant, int customerId, CancellationToken ct) =>
        await _customers.GetAsync(tenant.AccountId, customerId, ct) ?? throw new NotFoundException("Customer");

    public async Task<CustomerResponse> CreateAsync(TenantContext tenant, SaveCustomerRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationException("Name is required");
        }

        var write = new CustomerWrite
        {
            BranchId = tenant.BranchId,
            Code = await _numbers.NextAsync(tenant.AccountId, 0, SeriesCodes.Customer, ct),
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Email = Clean(request.Email)?.ToLowerInvariant(),
            Phone = Clean(request.Phone),
            CustomerType = request.CustomerType,
            IsActive = request.IsActive,
        };

        var id = await _customers.InsertAsync(tenant.AccountId, write, tenant.UserId, ct);

        return await GetAsync(tenant, id, ct);
    }

    public async Task<CustomerResponse> UpdateAsync(TenantContext tenant, int customerId, SaveCustomerRequest request, CancellationToken ct)
    {
        var current = await GetAsync(tenant, customerId, ct);
        await _customers.UpdateAsync(tenant.AccountId, customerId, ToWrite(request, current), tenant.UserId, ct);

        return await GetAsync(tenant, customerId, ct);
    }

    private static CustomerWrite ToWrite(SaveCustomerRequest r, CustomerResponse current) => new()
    {
        BranchId = 0,
        UserId = current.UserId,
        Code = current.Code,
        Name = string.IsNullOrWhiteSpace(r.Name) ? current.Name : r.Name.Trim(),
        NameBn = Clean(r.NameBn),
        Email = Clean(r.Email)?.ToLowerInvariant(),
        Phone = Clean(r.Phone),
        CustomerType = r.CustomerType,
        IsActive = r.IsActive,
    };

    private static AddressWrite ToAddress(CustomerResponse customer, SaveAddressRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.AddressLine1) || string.IsNullOrWhiteSpace(r.City))
        {
            throw new ValidationException("Address line and city are required");
        }

        var phone = Clean(r.Phone) ?? customer.Phone ?? throw new ValidationException("A phone number is required for delivery");

        return new AddressWrite
        {
            CustomerId = customer.CustomerId,
            Label = Clean(r.Label) ?? "Home",
            RecipientName = Clean(r.RecipientName) ?? customer.Name,
            Phone = phone,
            AddressLine1 = r.AddressLine1.Trim(),
            AddressLine2 = Clean(r.AddressLine2),
            Area = Clean(r.Area),
            City = r.City.Trim(),
            PostalCode = Clean(r.PostalCode),
            IsDefaultShipping = r.IsDefaultShipping,
            IsDefaultBilling = r.IsDefaultBilling,
        };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
