using System.Data;
using be.Features.Inventory;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using be.Infrastructure.Persistence;

namespace be.Features.Products;

public sealed record SaveProductRequest(string Sku, string Name, string Unit, decimal MinStock, bool IsActive = true);
public sealed record UpdateProductDetails(string Sku, string Name, string Unit, bool IsActive);
public sealed record SetMinStock(decimal Expected, decimal Value);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/inventory/products").WithTags("Products");
        products.MapGet("/{id:guid}", async Task<Results<Ok<ProductDto>, NotFound, ProblemHttpResult>> (Guid id, IInventoryReader reader, CancellationToken ct) =>
        {
            try
            {
                var product = (await reader.GetProductsAsync(ct)).FirstOrDefault(p => p.Id == id);
                return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("GetProduct").ProducesProblem(503);
        products.MapPost("/", async Task<Results<Created<ProductDto>, ValidationProblem, Conflict<ProblemDetails>, ProblemHttpResult>>
            (SaveProductRequest input, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            var errors = Validate(input);
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);
            try
            {
                await using var connection = await procedures.OpenConnectionAsync(ct);
                var id = Guid.NewGuid();
                await using var command = procedures.CreateCommand("dbo.usp_Product_Create", connection);
                SetParameters(command, input, id);
                await command.ExecuteNonQueryAsync(ct);
                return TypedResults.Created($"/api/inventory/products/{id}", Product(id, input));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(new ProblemDetails { Title = "Mã SKU đã tồn tại.", Status = 409 }); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("CreateProduct").ProducesProblem(503);
        products.MapPut("/{id:guid}", async Task<Results<Ok<ProductDto>, ValidationProblem, NotFound, Conflict<ProblemDetails>, ProblemHttpResult>>
            (Guid id, SaveProductRequest input, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            var errors = Validate(input);
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);
            try
            {
                await using var connection = await procedures.OpenConnectionAsync(ct);
                await using var command = procedures.CreateCommand("dbo.usp_Product_Update", connection);
                SetParameters(command, input, id);
                if (await command.ExecuteNonQueryAsync(ct) == 0) return TypedResults.NotFound();
                return TypedResults.Ok(Product(id, input));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(new ProblemDetails { Title = "Mã SKU đã tồn tại.", Status = 409 }); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("UpdateProduct").ProducesProblem(503);
        products.MapPut("/{id:guid}/details", async Task<Results<NoContent, ValidationProblem, NotFound, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid id, UpdateProductDetails input, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            var errors = Validate(new SaveProductRequest(input.Sku, input.Name, input.Unit, 0, input.IsActive));
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);
            try {
                var updated = await procedures.QueryAsync("dbo.usp_Product_UpdateDetails", p => { p.Add("@id", SqlDbType.UniqueIdentifier).Value = id; p.Add("@sku", SqlDbType.NVarChar, 100).Value = input.Sku.Trim(); p.Add("@name", SqlDbType.NVarChar, 200).Value = input.Name.Trim(); p.Add("@unit", SqlDbType.NVarChar, 50).Value = input.Unit.Trim(); p.Add("@active", SqlDbType.Bit).Value = input.IsActive; }, async (reader, token) => await reader.ReadAsync(token) ? reader.GetInt32(0) : 0, ct);
                return updated == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
            } catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(new ProblemDetails { Title = "Mã SKU đã tồn tại.", Status = 409 }); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("UpdateProductDetails").ProducesProblem(503);
        products.MapPut("/{id:guid}/min-stock", async Task<Results<NoContent, BadRequest, Conflict, ProblemHttpResult>> (Guid id, SetMinStock input, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            if (input.Expected < 0 || input.Value < 0 || input.Expected >= 1000000000000000m || input.Value >= 1000000000000000m || decimal.Round(input.Expected,3)!=input.Expected || decimal.Round(input.Value,3)!=input.Value) return TypedResults.BadRequest();
            try { var updated=await procedures.QueryAsync("dbo.usp_Product_SetMinStock",p=>{p.Add("@id",SqlDbType.UniqueIdentifier).Value=id; var expected=p.Add("@expected",SqlDbType.Decimal); expected.Precision=18; expected.Scale=3; expected.Value=input.Expected; var value=p.Add("@value",SqlDbType.Decimal); value.Precision=18; value.Scale=3; value.Value=input.Value;},async (reader,token)=>await reader.ReadAsync(token)?reader.GetInt32(0):0,ct); return updated == 0 ? TypedResults.Conflict() : TypedResults.NoContent(); }
            catch(Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Unavailable(); }
        }).WithName("SetProductMinStock");
        return app;
    }

    private static Dictionary<string, string[]> Validate(SaveProductRequest input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.Sku) || input.Sku.Trim().Length > 100) errors[nameof(input.Sku)] = ["SKU bắt buộc và tối đa 100 ký tự."];
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 200) errors[nameof(input.Name)] = ["Tên bắt buộc và tối đa 200 ký tự."];
        if (string.IsNullOrWhiteSpace(input.Unit) || input.Unit.Trim().Length > 50) errors[nameof(input.Unit)] = ["Đơn vị bắt buộc và tối đa 50 ký tự."];
        if (input.MinStock < 0 || input.MinStock >= 1000000000000000m || decimal.Round(input.MinStock, 3) != input.MinStock) errors[nameof(input.MinStock)] = ["Tồn tối thiểu phải không âm và có tối đa 3 chữ số thập phân."];
        return errors;
    }
    private static void SetParameters(SqlCommand command, SaveProductRequest input, Guid id)
    {
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        command.Parameters.Add("@sku", SqlDbType.NVarChar, 100).Value = input.Sku.Trim();
        command.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value = input.Name.Trim();
        command.Parameters.Add("@unit", SqlDbType.NVarChar, 50).Value = input.Unit.Trim();
        var min = command.Parameters.Add("@min", SqlDbType.Decimal); min.Precision = 18; min.Scale = 3; min.Value = input.MinStock;
        command.Parameters.Add("@active", SqlDbType.Bit).Value = input.IsActive;
    }
    private static ProductDto Product(Guid id, SaveProductRequest p) => new(id, p.Sku.Trim(), p.Name.Trim(), p.Unit.Trim(), p.MinStock, p.IsActive);
    private static ProblemHttpResult Unavailable() => TypedResults.Problem(statusCode: 503, title: "Không thể kết nối cơ sở dữ liệu kho.");
}
