using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.ScanEngine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ECommerceSaaS.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    static ApiFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", TestDatabase.ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-test-signing-key-do-not-use-anywhere-else-0123456789");
        Environment.SetEnvironmentVariable("Auth__MaxFailedAccessAttempts", "5");
        Environment.SetEnvironmentVariable("Auth__LockoutMinutes", "15");
        Environment.SetEnvironmentVariable("RateLimit__LoginPermitLimit", "100000");
        Environment.SetEnvironmentVariable("RateLimit__GuestPermitLimit", "100000");
        Environment.SetEnvironmentVariable("RateLimit__RefreshPermitLimit", "100000");
        Environment.SetEnvironmentVariable("PayloadEncryption__Key", PayloadKey);
        Environment.SetEnvironmentVariable("Auth__RevealVerificationCodes", "true");
        Environment.SetEnvironmentVariable("Payments__OnlineEnabled", "true");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IPushSender>(Push);

            // Never the real product databases from a test run: one fake that answers what a test gave it.
            services.RemoveAll<IProductSource>();
            services.AddSingleton<IProductSource>(Products);
        });
    }

    public RecordingPushSender Push { get; } = new();

    public FakeProductSource Products { get; } = new();

    public Task InitializeAsync() => TestDatabase.EnsureReadyAsync();

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public async Task<HttpClient> CreateSignedInClientAsync(string accountCode, string userNameOrEmail, string password)
    {
        var client = CreateClient();
        var session = await SignInAsync(client, accountCode, userNameOrEmail, password);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        return client;
    }

    public static async Task<SessionPayload> SignInAsync(HttpClient client, string accountCode, string userNameOrEmail, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { accountCode, userNameOrEmail, password });
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(Json)
            ?? throw new InvalidOperationException("Login returned no body.");

        return envelope.Data ?? throw new InvalidOperationException("Login returned no session.");
    }

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public const string PayloadKey = "integration-test-payload-key-do-not-use-anywhere-else-0123456789";
}

/// <summary>Stands in for Open Food Facts: knows the packs a test told it about, counts what it was asked.</summary>
public sealed class FakeProductSource : IProductSource
{
    private readonly ConcurrentDictionary<string, SourceProduct> _known = new();
    private readonly ConcurrentDictionary<string, int> _asked = new();

    public string Key => ProductSources.OpenFoodFacts;

    public void Know(string barcodeKey, string name, string? brand = null, string? quantity = null, string? imageUrl = null, string? language = null) =>
        _known[barcodeKey] = new SourceProduct
        {
            BarcodeKey = barcodeKey, Source = Key, Found = true, Name = name, Brand = brand, Quantity = quantity, ImageUrl = imageUrl,
            NameLanguage = language,
        };

    public int TimesAsked(string barcodeKey) => _asked.GetValueOrDefault(barcodeKey);

    public Task<SourceProduct?> LookupAsync(string barcodeKey, CancellationToken ct)
    {
        _asked.AddOrUpdate(barcodeKey, 1, (_, n) => n + 1);

        return Task.FromResult<SourceProduct?>(_known.TryGetValue(barcodeKey, out var product)
            ? product
            : new SourceProduct { BarcodeKey = barcodeKey, Source = Key, Found = false });
    }
}

public sealed class RecordingPushSender : IPushSender
{
    private readonly List<(IReadOnlyList<string> Tokens, PushMessage Message)> _sent = [];

    public bool IsConfigured => true;

    public IReadOnlyList<(IReadOnlyList<string> Tokens, PushMessage Message)> Sent
    {
        get { lock (_sent) { return _sent.ToList(); } }
    }

    public Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct)
    {
        lock (_sent) { _sent.Add((tokens.ToList(), message)); }

        return Task.FromResult<IReadOnlyList<string>>([]);
    }
}


public sealed record Envelope<T>(bool Success, string Message, T? Data, IReadOnlyList<FieldError>? Errors);

public sealed record FieldError(string Field, string Message);

public sealed record SessionPayload(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserPayload User,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<BranchPayload> Branches,
    bool HasAllBranches,
    int ActiveBranchId,
    VerificationPayload? Verification);

public sealed record VerificationPayload(string Channel, string Target, DateTime ExpiresAt, string? DevCode);

public sealed record UserPayload(int UserId, string FullName, string? Email, string? Phone, string UserType);

public sealed record BranchPayload(int BranchId, string Name, bool IsDefault);

public sealed record PagePayload<T>(IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize, int TotalPages);

public sealed record BranchRow(int BranchId, string BranchCode, string Name, bool IsDefault, bool IsActive);

public sealed record WarehouseRow(int WarehouseId, int BranchId, string BranchName, string WarehouseCode, string Name);

public sealed record UserRow(int UserId, string UserName, string Email, string FullName, string UserType, bool IsActive);

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>;
