using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;
using System.Data;

namespace be.Features.Issues;

public sealed record IssueLineDto(Guid Id, Guid LotProductId, string Sku, string ProductName, string LotCode, decimal Quantity, string Unit);
public sealed record IssueDto(Guid Id, string IssueNo, string Status, string? Recipient, DateOnly IssueDate, List<IssueLineDto> Lines);

public static class IssueEndpoints
{
    public static IEndpointRouteBuilder MapIssues(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/inventory/issues/{id:guid}", async Task<Results<Ok<IssueDto>, NotFound, ProblemHttpResult>> (Guid id, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            try { var issue = (await ReadIssues(procedures, id, ct)).FirstOrDefault(); return issue is null ? TypedResults.NotFound() : TypedResults.Ok(issue); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetIssue").WithTags("Issues").ProducesProblem(503);
        app.MapGet("/api/inventory/issues", async Task<Results<Ok<IReadOnlyList<IssueDto>>, ProblemHttpResult>> (IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            try { return TypedResults.Ok(await ReadIssues(procedures, null, ct)); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetIssues").WithTags("Issues").ProducesProblem(503);
        return app;
    }
    private static Task<IReadOnlyList<IssueDto>> ReadIssues(IStoredProcedureExecutor procedures, Guid? id, CancellationToken ct) => procedures.QueryAsync<IReadOnlyList<IssueDto>>("dbo.usp_InventoryIssues_List", p => p.Add("@id", SqlDbType.UniqueIdentifier).Value = (object?)id ?? DBNull.Value, async (reader, token) =>
    {
        var issues = new Dictionary<Guid, IssueDto>();
        while (await reader.ReadAsync(token))
        {
            var issueId = reader.GetGuid(0);
            if (!issues.TryGetValue(issueId, out var issue))
            {
                issue = new(issueId, reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), DateOnly.FromDateTime(reader.GetDateTime(4)), []);
                issues.Add(issueId, issue);
            }
            if (!reader.IsDBNull(5)) issue.Lines.Add(new(reader.GetGuid(5), reader.GetGuid(6), reader.GetString(7), reader.GetString(8), reader.GetString(9), reader.GetDecimal(10), reader.GetString(11)));
        }
        return issues.Values.ToList();
    }, ct);
    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kết nối cơ sở dữ liệu kho.");
}
