using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Inventory;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventory(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/inventory").WithTags("Inventory");
        group.MapGet("/products", async Task<Results<Ok<IReadOnlyList<ProductDto>>, ProblemHttpResult>> (IInventoryReader reader, CancellationToken ct) =>
        {
            try { return TypedResults.Ok(await reader.GetProductsAsync(ct)); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetProducts").ProducesProblem(503);
        group.MapGet("/stock", async Task<Results<Ok<IReadOnlyList<StockDto>>, ProblemHttpResult>> (IInventoryReader reader, CancellationToken ct) =>
        {
            try { return TypedResults.Ok(await reader.GetStockAsync(ct)); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetStock").ProducesProblem(503);
        group.MapGet("/receipts", async Task<Results<Ok<IReadOnlyList<ReceiptDto>>, ProblemHttpResult>> (IInventoryReader reader, CancellationToken ct) =>
        {
            try { return TypedResults.Ok(await reader.GetReceiptsAsync(ct)); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetReceipts").ProducesProblem(503);
        group.MapGet("/receipts/{id:guid}", async Task<Results<Ok<ReceiptDto>, NotFound, ProblemHttpResult>> (Guid id, IInventoryReader reader, CancellationToken ct) =>
        {
            try
            {
                var receipt = (await reader.GetReceiptsAsync(ct)).FirstOrDefault(item => item.Id == id);
                return receipt is null ? TypedResults.NotFound() : TypedResults.Ok(receipt);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetReceipt").ProducesProblem(503);
        group.MapGet("/receipts/{receiptId:guid}/batches/{batchId:guid}", async Task<Results<Ok<ReceiptBatchDto>, NotFound, ProblemHttpResult>> (Guid receiptId, Guid batchId, IInventoryReader reader, CancellationToken ct) =>
        {
            try
            {
                var batch = (await reader.GetReceiptsAsync(ct)).FirstOrDefault(item => item.Id == receiptId)?.Batches.FirstOrDefault(item => item.Id == batchId);
                return batch is null ? TypedResults.NotFound() : TypedResults.Ok(batch);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetReceiptBatch").ProducesProblem(503);
        return endpoints;
    }

    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kết nối cơ sở dữ liệu kho.");
}

public sealed class InventoryConfigurationException() : Exception("ConnectionStrings:Inventory is not configured.");
