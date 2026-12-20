using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class InvoiceService : IInvoiceService
{
    private readonly IOrderService _orderService;
    private readonly IOrderRepository _orders;
    private readonly IAccountRepository _accounts;
    private readonly IBranchRepository _branches;
    private readonly ICustomerRepository _customers;
    private readonly IUserRepository _users;
    private readonly IInvoiceRenderer _renderer;
    private readonly IMailSender _mail;
    private readonly TimeProvider _clock;
    private readonly ILogger<InvoiceService> _logger;

    public InvoiceService(IOrderService orderService, IOrderRepository orders, IAccountRepository accounts, IBranchRepository branches, ICustomerRepository customers, IUserRepository users, IInvoiceRenderer renderer, IMailSender mail, TimeProvider clock, ILogger<InvoiceService> logger)
    {
        _orderService = orderService;
        _orders = orders;
        _accounts = accounts;
        _branches = branches;
        _customers = customers;
        _users = users;
        _renderer = renderer;
        _mail = mail;
        _clock = clock;
        _logger = logger;
    }

    public async Task<InvoiceDocument> GetAsync(TenantContext tenant, int headerId, CancellationToken ct)
    {
        var order = await _orderService.GetAsync(tenant, headerId, ct);

        return await BuildAsync(tenant.AccountId, order, ct);
    }

    public async Task<bool> EmailAsync(InvoiceMailJob job, CancellationToken ct)
    {
        var order = await _orders.GetAsync(job.AccountId, job.HeaderId, ct);

        if (order is null)
        {
            return false;
        }

        var customer = await _customers.GetAsync(job.AccountId, order.CustomerId, ct);

        if (customer is null || !customer.EmailInvoices)
        {
            return false;
        }

        var email = customer.Email;

        if (string.IsNullOrWhiteSpace(email) && customer.UserId > 0)
        {
            email = (await _users.GetAsync(job.AccountId, customer.UserId, ct))?.Email;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogInformation("Order {OrderNo} left the shop but customer {CustomerId} has no email for the invoice", order.OrderNo, customer.CustomerId);
            return false;
        }

        if (!_mail.IsConfigured)
        {
            _logger.LogWarning("No mail account configured - the invoice for {OrderNo} was not sent to {Email}", order.OrderNo, email);
            return false;
        }

        var document = await BuildAsync(job.AccountId, order, ct);
        var shop = (await _accounts.GetAsync(job.AccountId, ct))?.Name ?? string.Empty;

        var message = new MailMessageModel(
            email,
            $"Invoice {order.OrderNo} - {shop}",
            $"Your order {order.OrderNo} is on its way. The invoice is attached.\n\n"
            + $"আপনার অর্ডার {order.OrderNo} পথে আছে। চালানটি সংযুক্ত রইল।\n\n"
            + $"{shop}",
            new MailAttachment(document.FileName, "application/pdf", document.Content));

        if (!await _mail.SendAsync(message, ct))
        {
            return false;
        }

        await _orders.InsertHistoryAsync(job.AccountId, order.BranchId, order.HeaderId, order.Status, order.Status, $"Invoice emailed to {email}", job.ActingUserId, ct);
        _logger.LogInformation("Invoice for {OrderNo} emailed to {Email}", order.OrderNo, email);

        return true;
    }

    private async Task<InvoiceDocument> BuildAsync(int accountId, DTOs.Commerce.OrderResponse order, CancellationToken ct)
    {
        var shop = await _accounts.GetAsync(accountId, ct) ?? throw new NotFoundException("Shop");
        var branch = await _branches.GetAsync(accountId, order.BranchId, ct);
        var zone = ZoneOf(shop.TimeZoneId);

        var model = new InvoiceModel(
            shop,
            branch,
            order,
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(order.OrderDate, DateTimeKind.Utc), zone),
            TimeZoneInfo.ConvertTimeFromUtc(_clock.GetUtcNow().UtcDateTime, zone));

        return new InvoiceDocument($"{order.OrderNo}.pdf", _renderer.Render(model));
    }

    private static TimeZoneInfo ZoneOf(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception error) when (error is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
