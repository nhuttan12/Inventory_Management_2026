using System.Data;
using System.Security.Claims;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Sales;

public sealed record SalesLineInput(Guid MenuItemSizeId, int Quantity, List<Guid> OptionIds);
public sealed record CreateSalesOrder(string OrderNo, List<SalesLineInput> Lines);
public sealed record SalesOrderLineDto(Guid Id, string ItemName, string SizeName, int Quantity, decimal UnitPrice, decimal OptionTotal);
public sealed record SalesOrderDto(Guid Id, string OrderNo, string Status, DateTimeOffset CreatedAt, List<SalesOrderLineDto> Lines);
public sealed record SalesOrderCreated(Guid Id);
public sealed record UpdateSalesOrderStatus(string Status);

public static class SalesEndpoints
{
    public static IEndpointRouteBuilder MapSales(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sales/orders").WithTags("Sales").RequireAuthorization();
        group.MapGet("/", async Task<Results<Ok<IReadOnlyList<SalesOrderDto>>, ForbidHttpResult, ProblemHttpResult>> (DateOnly? from, DateOnly? to, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (from.HasValue && to.HasValue && from > to) return TypedResults.Problem(statusCode: 400, title: "Khoảng ngày không hợp lệ.");
            try
            {
                if (!await HasPermission(context, db, "sales.read", ct)) return TypedResults.Forbid();
                var rows = await db.QueryAsync("dbo.usp_SalesOrders_List", p => { p.Add("@from", SqlDbType.Date).Value = from.HasValue ? from.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value; p.Add("@to", SqlDbType.Date).Value = to.HasValue ? to.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value; }, async (reader, token) =>
                {
                    var orders = new Dictionary<Guid, SalesOrderDto>();
                    while (await reader.ReadAsync(token))
                    {
                        var id = reader.GetGuid(0);
                        if (!orders.TryGetValue(id, out var order)) { order = new(id, reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(4), []); orders.Add(id, order); }
                        if (!reader.IsDBNull(5)) order.Lines.Add(new(reader.GetGuid(5), reader.GetString(6), reader.GetString(7), reader.GetInt32(8), reader.GetDecimal(9), reader.GetDecimal(10)));
                    }
                    return (IReadOnlyList<SalesOrderDto>)orders.Values.ToList();
                }, ct);
                return TypedResults.Ok(rows);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải đơn bán."); }
        }).WithName("GetSalesOrders");
        group.MapPost("/", async Task<Results<Created<SalesOrderCreated>, BadRequest, ForbidHttpResult, Conflict, ProblemHttpResult>> (CreateSalesOrder input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return TypedResults.BadRequest();
            if (string.IsNullOrWhiteSpace(input.OrderNo) || input.OrderNo.Length > 50 || input.Lines is not { Count: > 0 and <= 100 } || input.Lines.Any(line => line.MenuItemSizeId == Guid.Empty || line.Quantity is < 1 or > 1000 || line.OptionIds is null or { Count: > 50 } || line.OptionIds.Distinct().Count() != line.OptionIds.Count)) return TypedResults.BadRequest();
            var id = Guid.NewGuid();
            try
            {
                if (!await HasPermission(context, db, "sales.write", ct)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct);
                await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await using (var header = db.CreateCommand("dbo.usp_SalesOrder_Create", connection, tx)) { header.Parameters.AddWithValue("@id", id); header.Parameters.AddWithValue("@number", input.OrderNo.Trim()); header.Parameters.AddWithValue("@user", userId); await header.ExecuteNonQueryAsync(ct); }
                foreach (var source in input.Lines)
                {
                    var lineId = Guid.NewGuid();
                    await using (var line = db.CreateCommand("dbo.usp_SalesOrderLine_Create", connection, tx)) { line.Parameters.AddWithValue("@id", lineId); line.Parameters.AddWithValue("@order", id); line.Parameters.AddWithValue("@size", source.MenuItemSizeId); line.Parameters.AddWithValue("@quantity", source.Quantity); await line.ExecuteNonQueryAsync(ct); }
                    foreach (var optionId in source.OptionIds) { await using var option = db.CreateCommand("dbo.usp_SalesOrderOption_Create", connection, tx); option.Parameters.AddWithValue("@line", lineId); option.Parameters.AddWithValue("@option", optionId); await option.ExecuteNonQueryAsync(ct); }
                }
                await using (var validate = db.CreateCommand("dbo.usp_SalesOrder_Validate", connection, tx)) { validate.Parameters.AddWithValue("@order", id); await validate.ExecuteNonQueryAsync(ct); }
                await tx.CommitAsync(ct);
                return TypedResults.Created($"/api/sales/orders/{id}", new SalesOrderCreated(id));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(); }
            catch (SqlException ex) when (ex.Number is 51120 or 51121 or 51122 or 51123 or 547) { return TypedResults.BadRequest(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể lưu đơn bán."); }
        }).WithName("CreateSalesOrder");
        group.MapPost("/{id:guid}/status", async Task<Results<NoContent, BadRequest, ForbidHttpResult, Conflict, ProblemHttpResult>> (Guid id, UpdateSalesOrderStatus input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (input.Status is not ("Completed" or "Cancelled")) return TypedResults.BadRequest();
            try
            {
                if (!await HasPermission(context, db, "sales.write", ct)) return TypedResults.Forbid();
                if (input.Status == "Completed")
                {
                    if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return TypedResults.Forbid();
                    await using var connection = await db.OpenConnectionAsync(ct);
                    await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    await using var command = db.CreateCommand("dbo.usp_SalesOrder_Complete", connection, tx);
                    command.Parameters.AddWithValue("@id", id); command.Parameters.AddWithValue("@user", userId);
                    await command.ExecuteNonQueryAsync(ct); await tx.CommitAsync(ct);
                    return TypedResults.NoContent();
                }
                var changed = await db.QueryAsync("dbo.usp_SalesOrder_ChangeStatus", p => { p.Add("@id", SqlDbType.UniqueIdentifier).Value = id; p.Add("@status", SqlDbType.NVarChar, 20).Value = input.Status; }, async (reader, token) => await reader.ReadAsync(token) ? reader.GetInt32(0) : 0, ct);
                if (changed == 0) return TypedResults.Conflict();
                return TypedResults.NoContent();
            }
            catch (SqlException ex) when (ex.Number is 51151 or 51152 or 51153) { return TypedResults.Problem(statusCode: 409, title: ex.Number == 51152 ? "Món chưa có công thức nguyên liệu." : ex.Number == 51153 ? "Không đủ nguyên liệu còn hạn trong kho." : "Đơn đã được xử lý hoặc không tồn tại."); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể cập nhật đơn."); }
        }).WithName("UpdateSalesOrderStatus");
        return app;
    }
    public static async Task<bool> HasPermission(HttpContext context, IStoredProcedureExecutor db, string permission, CancellationToken ct)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return false;
        return await db.QueryAsync("dbo.usp_User_HasPermission", p => { p.Add("@user", SqlDbType.UniqueIdentifier).Value = id; p.Add("@permission", SqlDbType.NVarChar, 100).Value = permission; }, async (reader, token) => await reader.ReadAsync(token) && reader.GetBoolean(0), ct);
    }
}
