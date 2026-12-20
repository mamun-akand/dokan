using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class WarehouseHierarchyTests
{
    private readonly ApiFactory _factory;

    public WarehouseHierarchyTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_warehouse_is_created_under_the_branch_it_names()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var branch = await CreateBranchAsync(owner);

        var code = UniqueCode("WH");
        var created = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = branch.BranchId, warehouseCode = code, name = "Test Store" });

        created.EnsureSuccessStatusCode();

        var warehouse = (await created.Content.ReadFromJsonAsync<Envelope<WarehouseRow>>(ApiFactory.Json))!.Data!;

        Assert.Equal(branch.BranchId, warehouse.BranchId);
        Assert.Equal(branch.Name, warehouse.BranchName);

        await CleanUpAsync(owner, branch.BranchId, warehouse.WarehouseId);
    }

    [Fact]
    public async Task A_warehouse_cannot_be_created_at_branch_zero()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var response = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = 0, warehouseCode = UniqueCode("WH"), name = "Nowhere" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_branch_still_holding_warehouses_cannot_be_deleted()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var branch = await CreateBranchAsync(owner);

        var created = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = branch.BranchId, warehouseCode = UniqueCode("WH"), name = "Test Store" });
        created.EnsureSuccessStatusCode();

        var warehouse = (await created.Content.ReadFromJsonAsync<Envelope<WarehouseRow>>(ApiFactory.Json))!.Data!;

        var refused = await owner.DeleteAsync($"/api/branches/{branch.BranchId}");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        await CleanUpAsync(owner, branch.BranchId, warehouse.WarehouseId);
    }

    [Fact]
    public async Task A_duplicate_warehouse_code_is_a_conflict()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var branch = await CreateBranchAsync(owner);
        var code = UniqueCode("WH");

        var first = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = branch.BranchId, warehouseCode = code, name = "First" });
        first.EnsureSuccessStatusCode();

        var second = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = branch.BranchId, warehouseCode = code, name = "Second" });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        var warehouse = (await first.Content.ReadFromJsonAsync<Envelope<WarehouseRow>>(ApiFactory.Json))!.Data!;
        await CleanUpAsync(owner, branch.BranchId, warehouse.WarehouseId);
    }

    [Fact]
    public async Task A_deleted_warehouse_stops_being_visible()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var branch = await CreateBranchAsync(owner);

        var created = await owner.PostAsJsonAsync("/api/warehouses", new { branchId = branch.BranchId, warehouseCode = UniqueCode("WH"), name = "Temporary" });
        created.EnsureSuccessStatusCode();

        var warehouse = (await created.Content.ReadFromJsonAsync<Envelope<WarehouseRow>>(ApiFactory.Json))!.Data!;

        var deleted = await owner.DeleteAsync($"/api/warehouses/{warehouse.WarehouseId}");
        deleted.EnsureSuccessStatusCode();

        var afterDelete = await owner.GetAsync($"/api/warehouses/{warehouse.WarehouseId}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);

        await owner.DeleteAsync($"/api/branches/{branch.BranchId}");
    }

    private static string UniqueCode(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..16];

    private static async Task<BranchRow> CreateBranchAsync(HttpClient owner)
    {
        var response = await owner.PostAsJsonAsync("/api/branches", new { branchCode = UniqueCode("BR"), name = $"Test Branch {Guid.NewGuid():N}"[..20] });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<Envelope<BranchRow>>(ApiFactory.Json))!.Data!;
    }

    private static async Task CleanUpAsync(HttpClient owner, int branchId, int warehouseId)
    {
        await owner.DeleteAsync($"/api/warehouses/{warehouseId}");
        await owner.DeleteAsync($"/api/branches/{branchId}");
    }
}
