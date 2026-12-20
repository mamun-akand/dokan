using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class TenantIsolationTests
{
    private readonly ApiFactory _factory;

    public TenantIsolationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Each_owner_sees_only_their_own_account()
    {
        var store = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var storeBranches = await ReadBranchesAsync(store);
        var otherBranches = await ReadBranchesAsync(other);

        Assert.Contains(storeBranches, b => b.BranchCode == "JSB");
        Assert.DoesNotContain(storeBranches, b => b.BranchCode == "MAIN");
        Assert.Contains(otherBranches, b => b.BranchCode == "MAIN");
        Assert.DoesNotContain(otherBranches, b => b.BranchCode == "JSB");
    }

    [Fact]
    public async Task Another_accounts_branch_id_is_not_found_rather_than_forbidden()
    {
        var store = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var foreignBranchId = (await ReadBranchesAsync(other)).Single(b => b.BranchCode == "MAIN").BranchId;

        var response = await store.GetAsync($"/api/branches/{foreignBranchId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Another_accounts_warehouse_id_is_not_found()
    {
        var store = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var foreign = await other.GetFromJsonAsync<Envelope<PagePayload<WarehouseRow>>>("/api/warehouses", ApiFactory.Json);
        var foreignWarehouseId = foreign!.Data!.Items.First().WarehouseId;

        var response = await store.GetAsync($"/api/warehouses/{foreignWarehouseId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_all_branch_owner_cannot_borrow_another_accounts_branch_header()
    {
        var store = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var foreignBranchId = (await ReadBranchesAsync(other)).Single(b => b.BranchCode == "MAIN").BranchId;

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/branches");
        request.Headers.Add("X-Branch-Id", foreignBranchId.ToString());

        var response = await store.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_warehouse_cannot_be_created_against_another_accounts_branch()
    {
        var store = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var foreignBranchId = (await ReadBranchesAsync(other)).Single(b => b.BranchCode == "MAIN").BranchId;

        var response = await store.PostAsJsonAsync("/api/warehouses", new
        {
            branchId = foreignBranchId,
            warehouseCode = $"X-{Guid.NewGuid():N}"[..20],
            name = "Should not exist",
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<IReadOnlyList<BranchRow>> ReadBranchesAsync(HttpClient client)
    {
        var envelope = await client.GetFromJsonAsync<Envelope<PagePayload<BranchRow>>>("/api/branches?pageSize=100", ApiFactory.Json);

        return envelope!.Data!.Items;
    }
}
