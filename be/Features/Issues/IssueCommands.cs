using System.Data;
using be.Features.Inventory;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using be.Infrastructure.Persistence;
using System.Security.Claims;
using be.Features.Notifications;

namespace be.Features.Issues;

public sealed record IssueLineInput(Guid LotProductId, decimal Quantity);
public sealed record CreateIssueRequest(string IssueNo, string? Recipient, DateOnly IssueDate, Guid CreatedByUserId, List<IssueLineInput> Lines);
public sealed record CreatedIssue(Guid Id);

public static class IssueCommands
{
    public static IEndpointRouteBuilder MapIssueCommands(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory/issues").WithTags("Issues");
        group.MapPost("/", async Task<Results<Created<CreatedIssue>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateIssueRequest request, HttpContext context, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Bad("Phiên đăng nhập không hợp lệ.");
            request = request with { CreatedByUserId = actor };
            if (string.IsNullOrWhiteSpace(request.IssueNo) || request.IssueNo.Trim().Length > 50 || request.Recipient?.Length > 200 || request.IssueDate == default || request.CreatedByUserId == Guid.Empty ||
                request.Lines is not { Count: > 0 and <= 100 } || request.Lines.Any(l => l is null || l.LotProductId == Guid.Empty || l.Quantity <= 0 || l.Quantity >= 1000000000000000m || decimal.Round(l.Quantity, 3) != l.Quantity) ||
                request.Lines.Select(l => l.LotProductId).Distinct().Count() != request.Lines.Count)
                return Bad("Thông tin phiếu xuất hoặc dòng xuất không hợp lệ.");
            try
            {
                await using var conn = await procedures.OpenConnectionAsync(ct);
                await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                var id = Guid.NewGuid();
                await using (var insert = procedures.CreateCommand("dbo.usp_Issue_Create", conn, tx))
                {
                    insert.Parameters.AddWithValue("@id", id); insert.Parameters.AddWithValue("@number", request.IssueNo.Trim());
                    insert.Parameters.AddWithValue("@recipient", (object?)request.Recipient?.Trim() ?? DBNull.Value); insert.Parameters.AddWithValue("@date", request.IssueDate.ToDateTime(TimeOnly.MinValue));
                    insert.Parameters.AddWithValue("@user", request.CreatedByUserId);
                    if (await insert.ExecuteNonQueryAsync(ct) == 0) return Bad("Người tạo không tồn tại hoặc đã bị khóa.");
                }
                foreach (var line in request.Lines.OrderBy(l => l.LotProductId))
                {
                    await using var insert = procedures.CreateCommand("dbo.usp_IssueLine_Create", conn, tx);
                    insert.Parameters.AddWithValue("@id", Guid.NewGuid()); insert.Parameters.AddWithValue("@issue", id); insert.Parameters.AddWithValue("@product", line.LotProductId);
                    var quantity = insert.Parameters.Add("@quantity", SqlDbType.Decimal); quantity.Precision = 18; quantity.Scale = 3; quantity.Value = line.Quantity;
                    if (await insert.ExecuteNonQueryAsync(ct) == 0) return Bad("Sản phẩm trong lô không tồn tại hoặc đợt chưa xác nhận.");
                }
                await tx.CommitAsync(ct);
                return TypedResults.Created($"/api/inventory/issues/{id}", new CreatedIssue(id));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict("Mã phiếu xuất đã tồn tại."); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("CreateIssue").ProducesProblem(503);
        group.MapPost("/{issueId:guid}/confirm", async Task<Results<Ok<CreatedIssue>, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid issueId, IStoredProcedureExecutor procedures, NotificationSocket sockets, CancellationToken ct) =>
        {
            try
            {
                await using var conn = await procedures.OpenConnectionAsync(ct);
                await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await using var command = procedures.CreateCommand("dbo.usp_Issue_Confirm", conn, tx);
                command.Parameters.AddWithValue("@issue", issueId);
                if ((int)(await command.ExecuteScalarAsync(ct))! == 0) return Conflict("Phiếu không còn là bản nháp hoặc số lượng xuất vượt tồn kho.");
                await NotificationEndpoints.CreateStockAsync(procedures, conn, tx, "issue", issueId, ct);
                await tx.CommitAsync(ct);
                await sockets.ChangedAsync();
                return TypedResults.Ok(new CreatedIssue(issueId));
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("ConfirmIssue").ProducesProblem(503);
        return app;
    }
    private static BadRequest<ProblemDetails> Bad(string title) => TypedResults.BadRequest(new ProblemDetails { Title = title, Status = 400 });
    private static Conflict<ProblemDetails> Conflict(string title) => TypedResults.Conflict(new ProblemDetails { Title = title, Status = 409 });
    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kết nối cơ sở dữ liệu kho.");
}
