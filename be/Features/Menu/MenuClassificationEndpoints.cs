using System.Data;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace be.Features.Menu;

public sealed record UpdateMenuName(string Name);
public sealed record UpdateMenuOption(string Name, decimal PriceAdjustment);
public sealed record UpdateMenuPrice(decimal Price);

public static class MenuClassificationEndpoints
{
    public static IEndpointRouteBuilder MapMenuClassificationEditing(this IEndpointRouteBuilder app)
    {
        var menu = app.MapGroup("/api/menu").WithTags("Menu");
        menu.MapPut("/categories/{id:guid}", (Guid id, UpdateMenuName input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !TextValid(input.Name, 200) ? Task.FromResult<IResult>(Results.BadRequest()) : Update(db, "dbo.usp_MenuCategory_Update", id, p => Text(p, "@name", input.Name, 200), ct)).WithName("UpdateMenuCategory").Produces(204).Produces(400).Produces(404).Produces(409);
        menu.MapPut("/sizes/{id:guid}", (Guid id, CreateMenuSize input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !TextValid(input.Name, 100) || !TextValid(input.Code, 50) ? Task.FromResult<IResult>(Results.BadRequest()) : Update(db, "dbo.usp_MenuSize_Update", id, p => { Text(p, "@name", input.Name, 100); Text(p, "@code", input.Code, 50); p.Add("@sort", SqlDbType.Int).Value = input.SortOrder; }, ct)).WithName("UpdateMenuSize").Produces(204).Produces(400).Produces(404).Produces(409);
        menu.MapPut("/option-groups/{id:guid}", (Guid id, CreateMenuGroup input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !TextValid(input.Name, 100) || input.MinSelections < 0 || input.MaxSelections < 1 || input.MaxSelections < input.MinSelections ? Task.FromResult<IResult>(Results.BadRequest()) : Update(db, "dbo.usp_MenuOptionGroup_Update", id, p => { Text(p, "@name", input.Name, 100); p.Add("@min", SqlDbType.Int).Value = input.MinSelections; p.Add("@max", SqlDbType.Int).Value = input.MaxSelections; }, ct)).WithName("UpdateMenuOptionGroup").Produces(204).Produces(400).Produces(404).Produces(409);
        menu.MapPut("/options/{id:guid}", (Guid id, UpdateMenuOption input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !TextValid(input.Name, 100) || !PriceValid(input.PriceAdjustment) ? Task.FromResult<IResult>(Results.BadRequest()) : Update(db, "dbo.usp_MenuOption_Update", id, p => { Text(p, "@name", input.Name, 100); Price(p, input.PriceAdjustment); }, ct)).WithName("UpdateMenuOption").Produces(204).Produces(400).Produces(404).Produces(409);
        menu.MapPut("/items/{itemId:guid}/sizes/{sizeId:guid}/price", (Guid itemId, Guid sizeId, UpdateMenuPrice input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !PriceValid(input.Price) ? Task.FromResult<IResult>(Results.BadRequest()) : Update(db, "dbo.usp_MenuItemSize_UpdatePrice", null, p => { p.Add("@item", SqlDbType.UniqueIdentifier).Value = itemId; p.Add("@size", SqlDbType.UniqueIdentifier).Value = sizeId; Price(p, input.Price); }, ct)).WithName("UpdateMenuItemSizePrice").Produces(204).Produces(400).Produces(404).Produces(409);
        return app;
    }
    private static bool TextValid(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;
    private static bool PriceValid(decimal value) => value >= 0 && value < 10000000000000000m && decimal.Round(value, 2) == value;
    private static void Text(SqlParameterCollection p, string name, string value, int max) => p.Add(name, SqlDbType.NVarChar, max).Value = value.Trim();
    private static void Price(SqlParameterCollection p, decimal value) { var parameter = p.Add("@price", SqlDbType.Decimal); parameter.Precision = 18; parameter.Scale = 2; parameter.Value = value; }
    private static async Task<IResult> Update(IStoredProcedureExecutor db, string name, Guid? id, Action<SqlParameterCollection> fill, CancellationToken ct)
    {
        try {
            var count = await db.QueryAsync(name, p => { if (id.HasValue) p.Add("@id", SqlDbType.UniqueIdentifier).Value = id.Value; fill(p); }, async (reader, token) => await reader.ReadAsync(token) ? reader.GetInt32(0) : 0, ct);
            return count == 0 ? Results.NotFound() : Results.NoContent();
        } catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Results.Conflict(new { title = "Thông tin đã tồn tại." }); }
        catch (SqlException ex) when (ex.Number == 547) { return Results.BadRequest(new { title = "Dữ liệu không hợp lệ." }); }
        catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể cập nhật thực đơn."); }
    }
}
