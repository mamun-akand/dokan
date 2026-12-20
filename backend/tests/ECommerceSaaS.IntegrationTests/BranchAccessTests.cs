using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class BranchAccessTests
{
    private readonly ApiFactory _factory;

    public BranchAccessTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_staff_user_confined_to_one_branch_cannot_act_in_another()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var branches = await ReadBranchesAsync(owner);
        var joarShahara = branches.Single(b => b.BranchCode == "JSB");
        var bashundhara = branches.Single(b => b.BranchCode == "BSD");

        var staff = await CreateStaffAsync(owner, joarShahara.BranchId);
        var staffClient = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, staff.Email, staff.Password);

        var allowed = await SendWithBranchAsync(staffClient, joarShahara.BranchId);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        var refused = await SendWithBranchAsync(staffClient, bashundhara.BranchId);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    [Fact]
    public async Task A_staff_user_cannot_switch_to_a_branch_they_do_not_hold()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var branches = await ReadBranchesAsync(owner);
        var joarShahara = branches.Single(b => b.BranchCode == "JSB");
        var bashundhara = branches.Single(b => b.BranchCode == "BSD");

        var staff = await CreateStaffAsync(owner, joarShahara.BranchId);
        var staffClient = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, staff.Email, staff.Password);

        var response = await staffClient.PostAsJsonAsync("/api/auth/switch-branch", new { branchId = bashundhara.BranchId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Read_access_does_not_imply_write_access()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var joarShahara = (await ReadBranchesAsync(owner)).Single(b => b.BranchCode == "JSB");
        var staff = await CreateStaffAsync(owner, joarShahara.BranchId);
        var staffClient = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, staff.Email, staff.Password);

        var response = await staffClient.PostAsJsonAsync("/api/branches", new { branchCode = "NOPE", name = "Nope" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_user_with_no_role_holds_no_permissions()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var joarShahara = (await ReadBranchesAsync(owner)).Single(b => b.BranchCode == "JSB");
        var staff = await CreateStaffAsync(owner, joarShahara.BranchId, assignStaffRole: false);
        var staffClient = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, staff.Email, staff.Password);

        var me = await staffClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var branches = await staffClient.GetAsync("/api/branches");
        Assert.Equal(HttpStatusCode.Forbidden, branches.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendWithBranchAsync(HttpClient client, int branchId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/warehouses");
        request.Headers.Add("X-Branch-Id", branchId.ToString());

        return await client.SendAsync(request);
    }

    private static async Task<IReadOnlyList<BranchRow>> ReadBranchesAsync(HttpClient client)
    {
        var envelope = await client.GetFromJsonAsync<Envelope<PagePayload<BranchRow>>>("/api/branches?pageSize=100", ApiFactory.Json);

        return envelope!.Data!.Items;
    }

    [Fact]
    public async Task Staff_only_look_they_see_orders_and_stock_but_change_nothing()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var joarShahara = (await ReadBranchesAsync(owner)).Single(b => b.BranchCode == "JSB");
        var staff = await CreateStaffAsync(owner, joarShahara.BranchId);
        var staffClient = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, staff.Email, staff.Password);

        var me = (await staffClient.GetFromJsonAsync<Envelope<SessionPayloadLite>>("/api/auth/me", ApiFactory.Json))!.Data!;
        Assert.Contains("order.read", me.Permissions);
        Assert.Contains("stock.read", me.Permissions);
        Assert.Contains("payment.read", me.Permissions);
        Assert.DoesNotContain(me.Permissions, p => p.EndsWith(".update") || p.EndsWith(".create") || p.EndsWith(".delete") || p.EndsWith(".post") || p.EndsWith(".adjust") || p.EndsWith(".confirm") || p.EndsWith(".manage") || p.EndsWith(".price"));

        Assert.Equal(HttpStatusCode.OK, (await staffClient.GetAsync("/api/orders?pageSize=1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await staffClient.GetAsync("/api/stock?pageSize=1")).StatusCode);
        var orders = (await staffClient.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders?pageSize=1", ApiFactory.Json))!.Data!;
        if (orders.Items.Count > 0)
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await staffClient.PutAsJsonAsync($"/api/orders/{orders.Items[0].HeaderId}/status", new { status = "Confirmed" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staffClient.PostAsJsonAsync($"/api/payments/order/{orders.Items[0].HeaderId}/confirm-cash", new { })).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await staffClient.PostAsJsonAsync("/api/inventory/adjustment", new { warehouseId = 1, isIncrease = true, reason = "x", lines = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staffClient.PostAsJsonAsync("/api/items", new { name = "x", sellingPrice = 1 })).StatusCode);
    }

    private static async Task<(string Email, string Password)> CreateStaffAsync(HttpClient owner, int branchId, bool assignStaffRole = true)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"staff-{suffix}@noakhalistore.com";
        const string password = "Staff@12345";

        var created = await owner.PostAsJsonAsync("/api/users", new
        {
            userName = $"staff-{suffix}",
            email,
            fullName = "Test Staff",
            password,
            homeBranchId = branchId,
        });

        created.EnsureSuccessStatusCode();

        var user = (await created.Content.ReadFromJsonAsync<Envelope<UserRow>>(ApiFactory.Json))!.Data!;

        if (assignStaffRole)
        {
            var roles = await owner.GetFromJsonAsync<Envelope<PagePayload<RoleRow>>>("/api/roles?pageSize=100", ApiFactory.Json);
            var staffRole = roles!.Data!.Items.Single(r => r.RoleCode == "Staff");

            var assigned = await owner.PutAsJsonAsync($"/api/users/{user.UserId}/roles", new { roleIds = new[] { staffRole.RoleId } });
            assigned.EnsureSuccessStatusCode();
        }

        return (email, password);
    }
}

public sealed record RoleRow(int RoleId, string RoleCode, string Name, bool IsSystemRole, bool IsActive);

public sealed record SessionPayloadLite(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);
