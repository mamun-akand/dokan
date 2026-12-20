using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class AuthEndpointTests
{
    private readonly ApiFactory _factory;

    public AuthEndpointTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_returns_the_permissions_and_branches_the_owner_actually_holds()
    {
        var client = _factory.CreateClient();

        var session = await ApiFactory.SignInAsync(client, TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        Assert.True(session.HasAllBranches);
        Assert.Contains("AccountOwner", session.Roles);
        Assert.Contains("branch.create", session.Permissions);
        Assert.True(session.ActiveBranchId > 0);
    }

    [Theory]
    [InlineData("NOSUCHSHOP", TestDatabase.FirstAccountOwner, TestDatabase.Password)]
    [InlineData(TestDatabase.FirstAccountCode, "nobody@noakhalistore.com", TestDatabase.Password)]
    [InlineData(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, "WrongPassword1")]
    public async Task Every_kind_of_bad_login_gets_the_same_answer(string accountCode, string login, string password)
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { accountCode, userNameOrEmail = login, password });
        var body = await response.Content.ReadFromJsonAsync<Envelope<object>>(ApiFactory.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Invalid credentials", body!.Message);
    }

    [Fact]
    public async Task Five_failures_lock_the_account_even_if_the_next_password_is_right()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var victim = await CreateUserAsync(owner);
        var client = _factory.CreateClient();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var failed = await client.PostAsJsonAsync("/api/auth/login", new
            {
                accountCode = TestDatabase.FirstAccountCode,
                userNameOrEmail = victim.Email,
                password = "DefinitelyWrong1",
            });

            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var withCorrectPassword = await client.PostAsJsonAsync("/api/auth/login", new
        {
            accountCode = TestDatabase.FirstAccountCode,
            userNameOrEmail = victim.Email,
            password = victim.Password,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, withCorrectPassword.StatusCode);
    }

    [Fact]
    public async Task A_refresh_token_works_once_and_the_replay_kills_the_session()
    {
        var client = _factory.CreateClient();
        var session = await ApiFactory.SignInAsync(client, TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var first = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var replay = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var rotated = (await first.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;
        var afterReplay = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = rotated.RefreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, afterReplay.StatusCode);
    }

    [Fact]
    public async Task Self_registration_creates_a_customer_whatever_the_caller_asks_for()
    {
        var client = _factory.CreateClient();
        var email = $"shopper-{Guid.NewGuid():N}"[..24] + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            accountCode = TestDatabase.FirstAccountCode,
            fullName = "New Shopper",
            email,
            password = "Shopper@123",
            userType = 1,
        });

        response.EnsureSuccessStatusCode();

        var session = (await response.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;

        Assert.Equal("Customer", session.User.UserType);
        Assert.Contains("item.read", session.Permissions);
        Assert.DoesNotContain(session.Permissions, p => p.EndsWith(".create") || p.EndsWith(".update") || p.EndsWith(".delete"));
        Assert.False(session.HasAllBranches);
    }

    [Fact]
    public async Task Registering_on_a_shop_that_does_not_exist_is_a_404()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            accountCode = "NOSUCHSHOP",
            fullName = "Nobody",
            email = $"nobody-{Guid.NewGuid():N}"[..20] + "@example.com",
            password = "Shopper@123",
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_short_password_is_rejected_field_by_field()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            accountCode = TestDatabase.FirstAccountCode,
            fullName = "Weak Password",
            email = $"weak-{Guid.NewGuid():N}"[..20] + "@example.com",
            password = "abc",
        });

        var body = await response.Content.ReadFromJsonAsync<Envelope<object>>(ApiFactory.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(body!.Errors!, e => e.Field == "password");
    }

    [Fact]
    public async Task Changing_a_password_ends_every_session_that_user_had()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var user = await CreateUserAsync(owner);

        var client = _factory.CreateClient();
        var session = await ApiFactory.SignInAsync(client, TestDatabase.FirstAccountCode, user.Email, user.Password);

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);

        var changed = await client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = user.Password,
            newPassword = "Changed@45678",
        });

        changed.EnsureSuccessStatusCode();

        var afterChange = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterChange.StatusCode);

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshed.StatusCode);
    }

    private static async Task<(string Email, string Password)> CreateUserAsync(HttpClient owner)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"user-{suffix}@noakhalistore.com";
        const string password = "Staff@12345";

        var response = await owner.PostAsJsonAsync("/api/users", new
        {
            userName = $"user-{suffix}",
            email,
            fullName = "Test User",
            password,
            homeBranchId = 0,
        });

        response.EnsureSuccessStatusCode();

        return (email, password);
    }
}
