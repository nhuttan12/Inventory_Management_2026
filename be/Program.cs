using be.Features.AiChat;
using be.Infrastructure.Ai;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using be.Features.Products;
using be.Features.Issues;
using be.Features.Receipts;
using be.Features.Auth;
using be.Features.Menu;
using be.Features.Staff;
using be.Features.Sales;
using be.Features.Imports;
using be.Features.Settings;
using be.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddOpenApi();
builder.Services.AddGemini(builder.Configuration);
builder.Services.AddScoped<IInventoryReader, SqlInventoryReader>();
builder.Services.AddScoped<IStoredProcedureExecutor, StoredProcedureExecutor>();
builder.Services.AddScoped<IPermissionChecker, SqlPermissionChecker>();
builder.Services.AddScoped<IAuthUserStore, SqlAuthUserStore>();
builder.Services.AddScoped<IPasswordHasher<AuthUser>, PasswordHasher<AuthUser>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "stockwise.session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options => { options.RejectionStatusCode = StatusCodes.Status429TooManyRequests; options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })); });
var app = builder.Build();
app.UseAuthentication();
app.UseMiddleware<PermissionMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapAiChat();
app.MapAuth();
app.MapMenu();
app.MapMenuCommands();
app.MapStaff();
app.MapStaffCommands();
app.MapInventory();
app.MapProducts();
app.MapIssues();
app.MapIssueCommands();
app.MapReceiptCommands();
app.MapSales();
app.MapRecipes();
app.MapStockHistory();
app.MapExcelImport();
app.MapMenuEditing();
app.MapSettings();
app.Run();

public partial class Program;
