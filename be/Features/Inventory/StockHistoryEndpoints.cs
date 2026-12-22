using System.Data;
using be.Features.Sales;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace be.Features.Inventory;

public sealed record StockMovementDto(Guid Id, DateTimeOffset CreatedAt, decimal QuantityDelta, Guid ProductId, string Sku, string ProductName, string Unit, string LotCode, string? IssueNo, string ReceiptNo, string? AdjustmentReason);
public sealed record CreateStockAdjustment(Guid LotProductId, decimal ExpectedQuantity, decimal CountedQuantity, string Reason);
public static class StockHistoryEndpoints
{
    public static IEndpointRouteBuilder MapStockHistory(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/inventory/movements", async Task<Results<Ok<IReadOnlyList<StockMovementDto>>, ForbidHttpResult, ProblemHttpResult>> (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "inventory.read", ct)) return TypedResults.Forbid();
                var result = await db.QueryAsync("dbo.usp_StockMovementHistory_List", null, async (reader, token) => { var list = new List<StockMovementDto>(); while (await reader.ReadAsync(token)) list.Add(new(reader.GetGuid(0), reader.GetFieldValue<DateTimeOffset>(1), reader.GetDecimal(2), reader.GetGuid(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.IsDBNull(8) ? null : reader.GetString(8), reader.GetString(9), reader.IsDBNull(10) ? null : reader.GetString(10))); return (IReadOnlyList<StockMovementDto>)list; }, ct);
                return TypedResults.Ok(result);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải lịch sử biến động kho."); }
        }).WithName("GetStockMovements").WithTags("Inventory").RequireAuthorization();
        app.MapPost("/api/inventory/adjustments", async Task<Results<NoContent, BadRequest, ForbidHttpResult, Conflict, ProblemHttpResult>> (CreateStockAdjustment input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest" || input.LotProductId == Guid.Empty || input.ExpectedQuantity < 0 || input.CountedQuantity < 0 || input.ExpectedQuantity >= 1000000000000000m || input.CountedQuantity >= 1000000000000000m || decimal.Round(input.ExpectedQuantity, 3) != input.ExpectedQuantity || decimal.Round(input.CountedQuantity, 3) != input.CountedQuantity || string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Trim().Length > 500) return TypedResults.BadRequest();
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "inventory.write", ct) || !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct); await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct); await using var cmd = db.CreateCommand("dbo.usp_StockAdjustment_Create", connection, tx);
                cmd.Parameters.AddWithValue("@id", Guid.NewGuid()); cmd.Parameters.AddWithValue("@lot", input.LotProductId); cmd.Parameters.AddWithValue("@reason", input.Reason.Trim()); cmd.Parameters.AddWithValue("@user", userId);
                var expected = cmd.Parameters.Add("@expected", SqlDbType.Decimal); expected.Precision=18; expected.Scale=3; expected.Value=input.ExpectedQuantity;
                var counted = cmd.Parameters.Add("@counted", SqlDbType.Decimal); counted.Precision=18; counted.Scale=3; counted.Value=input.CountedQuantity;
                await cmd.ExecuteNonQueryAsync(ct); await tx.CommitAsync(ct); return TypedResults.NoContent();
            } catch (SqlException ex) when (ex.Number is 51171 or 51172 or 51173) { return TypedResults.Conflict(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể điều chỉnh tồn kho."); }
        }).WithName("CreateStockAdjustment").WithTags("Inventory").RequireAuthorization();
        return app;
    }
}
