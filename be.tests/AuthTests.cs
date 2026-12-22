using System.Net;
using System.Net.Http.Json;
using be.Features.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace be.tests;

public sealed class AuthTests
{
    [Fact]
    public async Task CookieSession_Login_Me_Logout_And_DisabledUser()
    {
        var store = new FakeStore();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing").ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthUserStore>(); services.AddSingleton<IAuthUserStore>(store);
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var missingHeader = await client.PostAsJsonAsync("/api/auth/login", new { userName = "tester", password = "password-123" });
        Assert.Equal(HttpStatusCode.BadRequest, missingHeader.StatusCode);
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "tester", password = "wrong" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "unknown", password = "password-123" })).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = "tester", password = "password-123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Tester", (await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me"))!.DisplayName);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "tester", password = "password-123" })).StatusCode);
        store.Disabled = true;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    private sealed class FakeStore : IAuthUserStore
    {
        private readonly AuthUser _user;
        public bool Disabled { get; set; }
        public FakeStore()
        {
            var user = new AuthUser(Guid.NewGuid(), "tester", "Tester", null, true);
            _user = user with { PasswordHash = new PasswordHasher<AuthUser>().HashPassword(user, "password-123") };
        }
        public Task<AuthUser?> FindByNameAsync(string userName, CancellationToken ct) => Task.FromResult(userName == _user.UserName ? _user with { IsActive = !Disabled } : null);
        public Task<AuthUser?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(id == _user.Id ? _user with { IsActive = !Disabled } : null);
    }
}
