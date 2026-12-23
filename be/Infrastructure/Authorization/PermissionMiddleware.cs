using System.Security.Claims;
using be.Features.Inventory;
using be.Features.Sales;
using be.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace be.Infrastructure.Authorization;

public interface IPermissionChecker
{
    Task<bool> HasPermission(HttpContext context, string permission, CancellationToken ct);
}
public sealed class SqlPermissionChecker(IStoredProcedureExecutor db) : IPermissionChecker
{
    public Task<bool> HasPermission(HttpContext context, string permission, CancellationToken ct) => SalesEndpoints.HasPermission(context, db, permission, ct);
}
public sealed class PermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IPermissionChecker permissions)
    {
        var path = context.Request.Path;
        string? permission = null;
        var read = HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method);
        if (path.StartsWithSegments("/api/inventory")) permission = read ? "inventory.read" : "inventory.write";
        else if (path.StartsWithSegments("/api/menu")) permission = read ? "menu.read" : "menu.write";
        else if (path.StartsWithSegments("/api/sales")) permission = read ? "sales.read" : "sales.write";
        else if (path.StartsWithSegments("/api/staff")) permission = "staff.manage";
        else if (path.StartsWithSegments("/api/chat")) permission = "inventory.read";
        else if (path.StartsWithSegments("/api/settings")) permission = read ? "menu.read" : "staff.manage";
        else if (path.StartsWithSegments("/api/notifications")) permission = "inventory.read";
        if (permission is null) { await next(context); return; }
        if (context.User.Identity?.IsAuthenticated != true || !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out _)) { context.Response.StatusCode = 401; return; }
        if (!read && context.Request.Headers["X-Requested-With"] != "XMLHttpRequest") { context.Response.StatusCode = 400; return; }
        try { if (!await permissions.HasPermission(context, permission, context.RequestAborted)) { context.Response.StatusCode = 403; return; } }
        catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { context.Response.StatusCode = 503; return; }
        await next(context);
    }
}
