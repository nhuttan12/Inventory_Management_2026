using System.Data;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace be.Features.Menu;

public sealed record CreateMenuCategory(string Name);
public sealed record CreateMenuSize(string Code, string Name, int SortOrder);
public sealed record CreateMenuGroup(string Name, int MinSelections, int MaxSelections);
public sealed record CreateMenuOption(Guid GroupId, string Name, decimal PriceAdjustment);
public sealed record CreateMenuItem(Guid CategoryId, string Code, string Name, string? Description);
public sealed record AssignMenuSize(Guid SizeId, decimal Price);
public sealed record AssignMenuGroup(Guid GroupId);
public sealed record MenuCreated(Guid Id);

public static class MenuCommands
{
    public static IEndpointRouteBuilder MapMenuCommands(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/menu").WithTags("Menu");
        group.MapPost("/categories", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateMenuCategory input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !ValidText(input.Name, 200) ? Bad() : await Execute(db, "dbo.usp_MenuCategory_Create", p => AddText(p, "@name", input.Name, 200), ct)).WithName("CreateMenuCategory");
        group.MapPost("/sizes", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateMenuSize input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !ValidText(input.Code, 50) || !ValidText(input.Name, 100) ? Bad() : await Execute(db, "dbo.usp_MenuSize_Create", p => { AddText(p, "@code", input.Code, 50); AddText(p, "@name", input.Name, 100); p.Add("@sort", SqlDbType.Int).Value = input.SortOrder; }, ct)).WithName("CreateMenuSize");
        group.MapPost("/option-groups", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateMenuGroup input, IStoredProcedureExecutor db, CancellationToken ct) =>
            !ValidText(input.Name, 100) || input.MinSelections < 0 || input.MaxSelections < 1 || input.MaxSelections < input.MinSelections ? Bad() : await Execute(db, "dbo.usp_MenuOptionGroup_Create", p => { AddText(p, "@name", input.Name, 100); p.Add("@min", SqlDbType.Int).Value = input.MinSelections; p.Add("@max", SqlDbType.Int).Value = input.MaxSelections; }, ct)).WithName("CreateMenuOptionGroup");
        group.MapPost("/options", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateMenuOption input, IStoredProcedureExecutor db, CancellationToken ct) =>
            input.GroupId == Guid.Empty || !ValidText(input.Name, 100) || !ValidPrice(input.PriceAdjustment) ? Bad() : await Execute(db, "dbo.usp_MenuOption_Create", p => { p.Add("@groupId", SqlDbType.UniqueIdentifier).Value = input.GroupId; AddText(p, "@name", input.Name, 100); AddPrice(p, input.PriceAdjustment); }, ct)).WithName("CreateMenuOption");
        group.MapPost("/items", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (CreateMenuItem input, IStoredProcedureExecutor db, CancellationToken ct) =>
            input.CategoryId == Guid.Empty || !ValidText(input.Code, 50) || !ValidText(input.Name, 200) || input.Description?.Length > 1000 ? Bad() : await Execute(db, "dbo.usp_MenuItem_Create", p => { p.Add("@category", SqlDbType.UniqueIdentifier).Value = input.CategoryId; AddText(p, "@code", input.Code, 50); AddText(p, "@name", input.Name, 200); p.Add("@description", SqlDbType.NVarChar, 1000).Value = (object?)input.Description?.Trim() ?? DBNull.Value; }, ct)).WithName("CreateMenuItem");
        group.MapPost("/items/{id:guid}/sizes", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid id, AssignMenuSize input, IStoredProcedureExecutor db, CancellationToken ct) =>
            id == Guid.Empty || input.SizeId == Guid.Empty || !ValidPrice(input.Price) ? Bad() : await Execute(db, "dbo.usp_MenuItemSize_Create", p => { p.Add("@item", SqlDbType.UniqueIdentifier).Value = id; p.Add("@size", SqlDbType.UniqueIdentifier).Value = input.SizeId; AddPrice(p, input.Price); }, ct)).WithName("AssignMenuItemSize");
        group.MapPost("/items/{id:guid}/option-groups", async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> (Guid id, AssignMenuGroup input, IStoredProcedureExecutor db, CancellationToken ct) =>
            id == Guid.Empty || input.GroupId == Guid.Empty ? Bad() : await Execute(db, "dbo.usp_MenuItemGroup_Create", p => { p.Add("@item", SqlDbType.UniqueIdentifier).Value = id; p.Add("@groupId", SqlDbType.UniqueIdentifier).Value = input.GroupId; }, ct, resultId: id)).WithName("AssignMenuItemGroup");
        return app;
    }
    private static async Task<Results<Ok<MenuCreated>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>, ProblemHttpResult>> Execute(IStoredProcedureExecutor db, string procedure, Action<SqlParameterCollection> fill, CancellationToken ct, Guid? resultId = null)
    {
        var id = resultId ?? Guid.NewGuid();
        try
        {
            await using var conn = await db.OpenConnectionAsync(ct);
            await using var cmd = db.CreateCommand(procedure, conn);
            if (resultId is null) cmd.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
            fill(cmd.Parameters);
            await cmd.ExecuteNonQueryAsync(ct);
            return TypedResults.Ok(new MenuCreated(id));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(new ProblemDetails { Title = "Thông tin đã tồn tại.", Status = 409 }); }
        catch (SqlException ex) when (ex.Number == 547) { return TypedResults.BadRequest(new ProblemDetails { Title = "Thông tin liên kết không hợp lệ.", Status = 400 }); }
        catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể lưu thực đơn."); }
    }
    private static bool ValidText(string? text, int max) => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= max;
    private static bool ValidPrice(decimal value) => value >= 0 && value < 10000000000000000m && decimal.Round(value, 2) == value;
    private static void AddText(SqlParameterCollection p, string name, string value, int length) => p.Add(name, SqlDbType.NVarChar, length).Value = value.Trim();
    private static void AddPrice(SqlParameterCollection p, decimal value) { var price = p.Add("@price", SqlDbType.Decimal); price.Precision = 18; price.Scale = 2; price.Value = value; }
    private static BadRequest<ProblemDetails> Bad() => TypedResults.BadRequest(new ProblemDetails { Title = "Dữ liệu thực đơn không hợp lệ.", Status = 400 });
}
