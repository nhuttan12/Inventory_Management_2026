using System.Security.Claims;
using be.Features.Inventory;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace be.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");
        group.MapGet("/me", async Task<Results<Ok<AuthUserResponse>, UnauthorizedHttpResult, ProblemHttpResult>> (HttpContext context, IAuthUserStore store, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return TypedResults.Unauthorized();
            try
            {
                var user = await store.FindByIdAsync(id, ct);
                if (user is not { IsActive: true }) { await context.SignOutAsync(); return TypedResults.Unauthorized(); }
                return TypedResults.Ok(ToResponse(user));
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetCurrentUser").ProducesProblem(503);
        group.MapPost("/login", async Task<Results<Ok<AuthUserResponse>, UnauthorizedHttpResult, BadRequest, ProblemHttpResult>> (LoginRequest input, HttpContext context, IAuthUserStore store, IPasswordHasher<AuthUser> hasher, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!IsBrowserRequest(context) || string.IsNullOrWhiteSpace(input.UserName) || input.UserName.Trim().Length > 100 || string.IsNullOrEmpty(input.Password) || input.Password.Length > 1024) return TypedResults.BadRequest();
            try
            {
                var user = await store.FindByNameAsync(input.UserName.Trim(), ct);
                if (user is not { IsActive: true, PasswordHash: not null } || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
                    return TypedResults.Unauthorized();
                var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.UserName)], CookieAuthenticationDefaults.AuthenticationScheme);
                await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true, AllowRefresh = false });
                return TypedResults.Ok(ToResponse(user));
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
            catch (FormatException) { return TypedResults.Unauthorized(); }
        }).WithName("Login").ProducesProblem(503).RequireRateLimiting("login");
        group.MapPost("/logout", async Task<Results<NoContent, BadRequest>> (HttpContext context) =>
        {
            if (!IsBrowserRequest(context)) return TypedResults.BadRequest();
            await context.SignOutAsync();
            return TypedResults.NoContent();
        }).WithName("Logout");
        return app;
    }
    private static bool IsBrowserRequest(HttpContext context) => context.Request.Headers["X-Requested-With"] == "XMLHttpRequest";
    private static AuthUserResponse ToResponse(AuthUser user) => new(user.Id, user.UserName, user.DisplayName);
    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kiểm tra phiên đăng nhập.");
}
