using System.Data;
using be.Features.Inventory;
using be.Features.Sales;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Menu;

public sealed record RecipeIngredient(Guid ProductId, string Name, string Sku, string Unit, decimal Quantity);
public sealed record SetRecipeIngredient(Guid ProductId, decimal Quantity);

public static class RecipeEndpoints
{
    public static IEndpointRouteBuilder MapRecipes(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/menu/sizes/{sizeId:guid}/recipe").WithTags("Recipes").RequireAuthorization();
        group.MapGet("/", async Task<Results<Ok<IReadOnlyList<RecipeIngredient>>, ForbidHttpResult, ProblemHttpResult>> (Guid sizeId, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.read", ct)) return TypedResults.Forbid();
                var result = await db.QueryAsync("dbo.usp_MenuRecipes_List", p => p.Add("@size", SqlDbType.UniqueIdentifier).Value = sizeId, async (reader, token) => { var items = new List<RecipeIngredient>(); while (await reader.ReadAsync(token)) items.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDecimal(4))); return (IReadOnlyList<RecipeIngredient>)items; }, ct);
                return TypedResults.Ok(result);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải công thức."); }
        }).WithName("GetRecipe");
        group.MapPut("/", async Task<Results<NoContent, BadRequest, ForbidHttpResult, ProblemHttpResult>> (Guid sizeId, SetRecipeIngredient input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (sizeId == Guid.Empty || input.ProductId == Guid.Empty || input.Quantity <= 0 || input.Quantity >= 1000000000000000m || decimal.Round(input.Quantity, 3) != input.Quantity) return TypedResults.BadRequest();
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.write", ct)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct); await using var cmd = db.CreateCommand("dbo.usp_MenuRecipe_Set", connection);
                cmd.Parameters.AddWithValue("@size", sizeId); cmd.Parameters.AddWithValue("@product", input.ProductId); var quantity = cmd.Parameters.Add("@quantity", SqlDbType.Decimal); quantity.Precision = 18; quantity.Scale = 3; quantity.Value = input.Quantity;
                await cmd.ExecuteNonQueryAsync(ct); return TypedResults.NoContent();
            } catch (SqlException ex) when (ex.Number is 51130 or 547) { return TypedResults.BadRequest(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể lưu công thức."); }
        }).WithName("SetRecipeIngredient");
        group.MapDelete("/{productId:guid}", async Task<Results<NoContent, ForbidHttpResult, ProblemHttpResult>> (Guid sizeId, Guid productId, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.write", ct)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct); await using var cmd = db.CreateCommand("dbo.usp_MenuRecipe_Delete", connection); cmd.Parameters.AddWithValue("@size", sizeId); cmd.Parameters.AddWithValue("@product", productId); await cmd.ExecuteNonQueryAsync(ct); return TypedResults.NoContent();
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể xóa nguyên liệu khỏi công thức."); }
        }).WithName("DeleteRecipeIngredient");
        var options = app.MapGroup("/api/menu/options/{optionId:guid}/recipe").WithTags("Recipes").RequireAuthorization();
        options.MapGet("/", async Task<Results<Ok<IReadOnlyList<RecipeIngredient>>, ForbidHttpResult, ProblemHttpResult>> (Guid optionId, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.read", ct)) return TypedResults.Forbid();
                var result = await db.QueryAsync("dbo.usp_MenuOptionRecipes_List", p => p.Add("@option", SqlDbType.UniqueIdentifier).Value = optionId, async (reader, token) => { var items = new List<RecipeIngredient>(); while (await reader.ReadAsync(token)) items.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDecimal(4))); return (IReadOnlyList<RecipeIngredient>)items; }, ct);
                return TypedResults.Ok(result);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải công thức topping."); }
        }).WithName("GetOptionRecipe");
        options.MapPut("/", async Task<Results<NoContent, BadRequest, ForbidHttpResult, ProblemHttpResult>> (Guid optionId, SetRecipeIngredient input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (optionId == Guid.Empty || input.ProductId == Guid.Empty || input.Quantity <= 0 || input.Quantity >= 1000000000000000m || decimal.Round(input.Quantity, 3) != input.Quantity) return TypedResults.BadRequest();
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.write", ct)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct); await using var cmd = db.CreateCommand("dbo.usp_MenuOptionRecipe_Set", connection);
                cmd.Parameters.AddWithValue("@option", optionId); cmd.Parameters.AddWithValue("@product", input.ProductId); var quantity = cmd.Parameters.Add("@quantity", SqlDbType.Decimal); quantity.Precision = 18; quantity.Scale = 3; quantity.Value = input.Quantity;
                await cmd.ExecuteNonQueryAsync(ct); return TypedResults.NoContent();
            } catch (SqlException ex) when (ex.Number is 51130 or 547) { return TypedResults.BadRequest(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể lưu công thức topping."); }
        }).WithName("SetOptionRecipeIngredient");
        options.MapDelete("/{productId:guid}", async Task<Results<NoContent, ForbidHttpResult, ProblemHttpResult>> (Guid optionId, Guid productId, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "menu.write", ct)) return TypedResults.Forbid();
                await using var connection = await db.OpenConnectionAsync(ct); await using var cmd = db.CreateCommand("dbo.usp_MenuOptionRecipe_Delete", connection); cmd.Parameters.AddWithValue("@option", optionId); cmd.Parameters.AddWithValue("@product", productId); await cmd.ExecuteNonQueryAsync(ct); return TypedResults.NoContent();
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể xóa nguyên liệu khỏi công thức topping."); }
        }).WithName("DeleteOptionRecipeIngredient");
        return app;
    }
}
