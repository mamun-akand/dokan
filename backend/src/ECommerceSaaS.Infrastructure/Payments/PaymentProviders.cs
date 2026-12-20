using System.Security.Cryptography;
using System.Text;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;

namespace ECommerceSaaS.Infrastructure.Payments;

public sealed class CashPaymentProvider : IPaymentProvider
{
    public string Name => PaymentProviders.Cash;

    public Task<ProviderInitiation> InitiateAsync(PaymentState payment, CancellationToken ct) =>
        Task.FromResult(new ProviderInitiation($"cash-{payment.PaymentId}", null));

    public bool VerifySignature(ProviderCallbackRequest callback) => false;
}

public sealed class MockPaymentProvider : IPaymentProvider
{
    private readonly byte[] _secret;

    public MockPaymentProvider(MockPaymentOptions options) => _secret = Encoding.UTF8.GetBytes(options.Secret);

    public string Name => PaymentProviders.Mock;

    public Task<ProviderInitiation> InitiateAsync(PaymentState payment, CancellationToken ct)
    {
        var reference = $"mock-{payment.PaymentId}-{Guid.NewGuid():N}";

        return Task.FromResult(new ProviderInitiation(reference, $"/pay/mock?ref={reference}&amount={payment.Amount}"));
    }

    public bool VerifySignature(ProviderCallbackRequest callback)
    {
        var expected = Sign(callback.ProviderReference, callback.TransactionId, callback.Status, callback.Amount);

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(callback.Signature ?? string.Empty));
    }

    public string Sign(string providerReference, string transactionId, string status, decimal amount)
    {
        var payload = $"{providerReference}|{transactionId}|{status.ToLowerInvariant()}|{amount:0.00}";

        return Convert.ToHexString(HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}

public sealed record MockPaymentOptions(string Secret);
