using ECommerceSaaS.Application.DTOs.Accounts;
using ECommerceSaaS.Application.DTOs.Branches;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;


public sealed record InvoiceDocument(string FileName, byte[] Content);

public sealed record InvoiceModel(AccountResponse Shop, BranchResponse? Branch, OrderResponse Order, DateTime OrderDateLocal, DateTime IssuedAtLocal);

public interface IInvoiceRenderer
{
    byte[] Render(InvoiceModel invoice);
}

public interface IInvoiceService
{
    Task<InvoiceDocument> GetAsync(TenantContext tenant, int headerId, CancellationToken ct);

    Task<bool> EmailAsync(InvoiceMailJob job, CancellationToken ct);
}

public sealed record InvoiceMailJob(int AccountId, int HeaderId, int ActingUserId);

public interface IInvoiceMailQueue
{
    void Enqueue(InvoiceMailJob job);
}


public sealed record MailAttachment(string FileName, string ContentType, byte[] Content);

public sealed record MailMessageModel(string To, string Subject, string Body, MailAttachment? Attachment = null);

public interface IMailSender
{
    bool IsConfigured { get; }

    Task<bool> SendAsync(MailMessageModel message, CancellationToken ct);
}
