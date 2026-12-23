using System.Data;
using System.Security.Claims;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace be.Features.Notifications;

public sealed record NotificationDto(Guid Id, string Kind, Guid EntityId, string Title, string Body, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt, Guid? DetailId);

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotifications(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notifications").RequireAuthorization();
        group.MapGet("/", async Task<IResult> (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var user)) return Results.Unauthorized();
            try { var items = await db.QueryAsync("dbo.usp_UserNotifications_List", p => p.Add("@user", SqlDbType.UniqueIdentifier).Value = user, async (r, token) => { var rows = new List<NotificationDto>(); while (await r.ReadAsync(token)) rows.Add(new(r.GetGuid(0),r.GetString(1),r.GetGuid(2),r.GetString(3),r.GetString(4),r.GetFieldValue<DateTimeOffset>(5),r.IsDBNull(6) ? null : r.GetFieldValue<DateTimeOffset>(6),r.IsDBNull(7) ? null : r.GetGuid(7))); return rows; }, ct); return Results.Ok(items); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tải thông báo."); }
        }).WithName("GetNotifications").Produces<List<NotificationDto>>(200).Produces(401).Produces(403).ProducesProblem(503);
        group.MapPut("/{id:guid}/read", async Task<IResult> (Guid id, HttpContext context, IStoredProcedureExecutor db, NotificationSocket sockets, CancellationToken ct) => {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var user)) return Results.Unauthorized();
            try { var updated = await db.QueryAsync("dbo.usp_UserNotification_MarkRead", p => { p.Add("@user",SqlDbType.UniqueIdentifier).Value=user; p.Add("@id",SqlDbType.UniqueIdentifier).Value=id; }, async (r,token) => await r.ReadAsync(token) ? r.GetInt32(0) : 0,ct); if (updated == 0) return Results.NotFound(); await sockets.ChangedAsync(); return Results.NoContent(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể cập nhật thông báo."); }
        }).WithName("MarkNotificationRead").Produces(204).Produces(404).Produces(403).ProducesProblem(503);
        group.MapGet("/socket", async (HttpContext context, NotificationSocket sockets, IWebHostEnvironment env) => {
            if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode=400; return; }
            var origin = context.Request.Headers.Origin.ToString();
            if (!Uri.TryCreate(origin,UriKind.Absolute,out var uri) || (uri.Authority != context.Request.Host.Value && !(env.IsDevelopment() && uri.Scheme == "http" && (uri.Authority == "127.0.0.1:5173" || uri.Authority == "localhost:5173")))) { context.Response.StatusCode=403; return; }
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            await sockets.RunAsync(socket, context.RequestAborted);
        });
        return app;
    }
    public static async Task CreateStockAsync(IStoredProcedureExecutor db, SqlConnection connection, SqlTransaction transaction, string kind, Guid id, CancellationToken ct)
    {
        await using var command=db.CreateCommand("dbo.usp_StockNotification_Create", connection, transaction);
        command.Parameters.Add("@kind",SqlDbType.VarChar,20).Value=kind; command.Parameters.Add("@entity",SqlDbType.UniqueIdentifier).Value=id;
        await command.ExecuteNonQueryAsync(ct);
    }
}
