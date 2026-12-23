using System.Data;
using be.Features.Inventory;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using be.Infrastructure.Persistence;
using System.Security.Claims;
using be.Features.Notifications;

namespace be.Features.Receipts;

public sealed record CreateReceiptRequest(string ReceiptNo, string? SupplierName, DateOnly ReceiptDate, Guid CreatedByUserId);
public sealed record ReceiptProductInput(Guid ProductId, decimal Quantity, string Unit, DateOnly? ManufacturedDate, DateOnly? ExpiryDate);
public sealed record ReceiptLotInput(string LotCode, List<ReceiptProductInput> Products);
public sealed record CreateBatchRequest(int BatchNo, DateOnly ReceivedDate, Guid CreatedByUserId, List<ReceiptLotInput> Lots);
public sealed record CreatedInventoryRecord(Guid Id);

public static class ReceiptCommands
{
    public static IEndpointRouteBuilder MapReceiptCommands(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory/receipts").WithTags("Receipts");
        group.MapPost("/", async Task<Results<Created<CreatedInventoryRecord>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateReceiptRequest request, HttpContext context, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Bad("Phiên đăng nhập không hợp lệ.");
            request = request with { CreatedByUserId = actor };
            if (string.IsNullOrWhiteSpace(request.ReceiptNo) || request.ReceiptNo.Trim().Length > 50 || request.SupplierName?.Length > 200 || request.CreatedByUserId == Guid.Empty || request.ReceiptDate == default)
                return Bad("Thông tin phiếu nhập không hợp lệ.");
            try
            {
                await using var conn = await procedures.OpenConnectionAsync(ct);
                await using var cmd = procedures.CreateCommand("dbo.usp_Receipt_Create", conn);
                var id = Guid.NewGuid();
                cmd.Parameters.AddWithValue("@id", id); cmd.Parameters.AddWithValue("@number", request.ReceiptNo.Trim());
                cmd.Parameters.AddWithValue("@supplier", (object?)request.SupplierName?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@date", request.ReceiptDate.ToDateTime(TimeOnly.MinValue)); cmd.Parameters.AddWithValue("@user", request.CreatedByUserId);
                if (await cmd.ExecuteNonQueryAsync(ct) == 0) return Bad("Người tạo không tồn tại hoặc đã bị khóa.");
                return TypedResults.Created($"/api/inventory/receipts/{id}", new CreatedInventoryRecord(id));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict("Mã phiếu nhập đã tồn tại."); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("CreateReceipt").ProducesProblem(503);

        group.MapPost("/{receiptId:guid}/batches", async Task<Results<Created<CreatedInventoryRecord>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid receiptId, CreateBatchRequest request, HttpContext context, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Bad("Phiên đăng nhập không hợp lệ.");
            request = request with { CreatedByUserId = actor };
            if (!Valid(request)) return Bad("Thông tin đợt nhập, lô hoặc sản phẩm không hợp lệ.");
            try
            {
                await using var conn = await procedures.OpenConnectionAsync(ct);
                await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await using (var check = procedures.CreateCommand("dbo.usp_ReceiptBatch_Check", conn, tx))
                {
                    check.Parameters.AddWithValue("@receipt", receiptId); check.Parameters.AddWithValue("@user", request.CreatedByUserId);
                    if ((int)(await check.ExecuteScalarAsync(ct))! == 0) return Bad("Phiếu không mở hoặc người tạo không hợp lệ.");
                }
                var batchId = Guid.NewGuid();
                await using (var insert = procedures.CreateCommand("dbo.usp_ReceiptBatch_Create", conn, tx))
                {
                    insert.Parameters.AddWithValue("@id", batchId); insert.Parameters.AddWithValue("@receipt", receiptId); insert.Parameters.AddWithValue("@number", request.BatchNo);
                    insert.Parameters.AddWithValue("@date", request.ReceivedDate.ToDateTime(TimeOnly.MinValue)); insert.Parameters.AddWithValue("@user", request.CreatedByUserId);
                    await insert.ExecuteNonQueryAsync(ct);
                }
                foreach (var lot in request.Lots)
                {
                    var lotId = Guid.NewGuid();
                    await using (var insertLot = procedures.CreateCommand("dbo.usp_ReceiptLot_Create", conn, tx))
                    {
                        insertLot.Parameters.AddWithValue("@id", lotId); insertLot.Parameters.AddWithValue("@batch", batchId); insertLot.Parameters.AddWithValue("@code", lot.LotCode.Trim());
                        await insertLot.ExecuteNonQueryAsync(ct);
                    }
                    foreach (var item in lot.Products)
                    {
                        await using var insertItem = procedures.CreateCommand("dbo.usp_LotProduct_Create", conn, tx);
                        insertItem.Parameters.AddWithValue("@id", Guid.NewGuid()); insertItem.Parameters.AddWithValue("@lot", lotId); insertItem.Parameters.AddWithValue("@product", item.ProductId);
                        var quantity = insertItem.Parameters.Add("@qty", SqlDbType.Decimal); quantity.Precision = 18; quantity.Scale = 3; quantity.Value = item.Quantity;
                        insertItem.Parameters.AddWithValue("@unit", item.Unit.Trim());
                        insertItem.Parameters.AddWithValue("@manufactured", (object?)item.ManufacturedDate?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
                        insertItem.Parameters.AddWithValue("@expiry", (object?)item.ExpiryDate?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
                        if (await insertItem.ExecuteNonQueryAsync(ct) == 0) return Bad("Sản phẩm không tồn tại, ngừng kinh doanh hoặc sai đơn vị.");
                    }
                }
                await tx.CommitAsync(ct);
                return TypedResults.Created($"/api/inventory/receipts/{receiptId}/batches/{batchId}", new CreatedInventoryRecord(batchId));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict("Số đợt hoặc mã lô đã tồn tại."); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("CreateReceiptBatch").ProducesProblem(503);

        group.MapPost("/{receiptId:guid}/batches/{batchId:guid}/confirm", async Task<Results<Ok<CreatedInventoryRecord>, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid receiptId, Guid batchId, IStoredProcedureExecutor procedures, NotificationSocket sockets, CancellationToken ct) =>
        {
            try
            {
                await using var conn = await procedures.OpenConnectionAsync(ct);
                await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await using var command = procedures.CreateCommand("dbo.usp_ReceiptBatch_Confirm", conn, tx);
                command.Parameters.AddWithValue("@batch", batchId); command.Parameters.AddWithValue("@receipt", receiptId);
                var confirmed = (bool)(await command.ExecuteScalarAsync(ct))!;
                if (!confirmed) return Conflict("Đợt không tồn tại, không còn là bản nháp hoặc chưa đủ sản phẩm hợp lệ.");
                await NotificationEndpoints.CreateStockAsync(procedures, conn, tx, "receipt", batchId, ct);
                await tx.CommitAsync(ct);
                await sockets.ChangedAsync();
                return TypedResults.Ok(new CreatedInventoryRecord(batchId));
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("ConfirmReceiptBatch").ProducesProblem(503);
        return app;
    }

    private static bool Valid(CreateBatchRequest request) => request.BatchNo > 0 && request.ReceivedDate != default && request.CreatedByUserId != Guid.Empty &&
        request.Lots is { Count: > 0 and <= 100 } && request.Lots.All(l => l is not null && !string.IsNullOrWhiteSpace(l.LotCode) && l.LotCode.Trim().Length <= 100 &&
        l.Products is { Count: > 0 and <= 100 } && l.Products.All(p => p is not null && p.ProductId != Guid.Empty && p.Quantity > 0 && p.Quantity < 1000000000000000m && decimal.Round(p.Quantity, 3) == p.Quantity &&
        !string.IsNullOrWhiteSpace(p.Unit) && p.Unit.Trim().Length <= 50 && (p.ManufacturedDate is null || p.ExpiryDate is null || p.ExpiryDate >= p.ManufacturedDate)));
    private static BadRequest<ProblemDetails> Bad(string title) => TypedResults.BadRequest(new ProblemDetails { Title = title, Status = 400 });
    private static Conflict<ProblemDetails> Conflict(string title) => TypedResults.Conflict(new ProblemDetails { Title = title, Status = 409 });
    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kết nối cơ sở dữ liệu kho.");
}
