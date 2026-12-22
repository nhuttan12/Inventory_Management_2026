using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Menu;

public sealed record MenuSizeDto(Guid Id, Guid SizeId, string Code, string Name, decimal Price, bool IsActive);
public sealed record MenuOptionDto(Guid Id, string Name, decimal PriceAdjustment, bool IsActive);
public sealed record MenuOptionGroupDto(Guid Id, string Name, int MinSelections, int MaxSelections, List<MenuOptionDto> Options);
public sealed record MenuItemDto(Guid Id, string Code, string Name, string? Description, bool IsActive, Guid CategoryId, string CategoryName, List<MenuSizeDto> Sizes, List<MenuOptionGroupDto> OptionGroups);
public sealed record MenuCategoryDefinition(Guid Id, string Name, bool IsActive);
public sealed record MenuSizeDefinition(Guid Id, string Code, string Name, int SortOrder, bool IsActive);
public sealed record MenuGroupDefinition(Guid Id, string Name, int MinSelections, int MaxSelections, bool IsActive, List<MenuOptionDto> Options);
public sealed record MenuMetadata(IReadOnlyList<MenuCategoryDefinition> Categories, IReadOnlyList<MenuSizeDefinition> Sizes, IReadOnlyList<MenuGroupDefinition> OptionGroups);

public static class MenuEndpoints
{
    public static IEndpointRouteBuilder MapMenu(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/menu/metadata", async Task<Results<Ok<MenuMetadata>, ProblemHttpResult>> (IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            try
            {
                var result = await procedures.QueryAsync("dbo.usp_MenuMetadata_List", null, async (reader, token) =>
                {
                    var categories = new List<MenuCategoryDefinition>();
                    while (await reader.ReadAsync(token)) categories.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetBoolean(2)));
                    await reader.NextResultAsync(token);
                    var sizes = new List<MenuSizeDefinition>();
                    while (await reader.ReadAsync(token)) sizes.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3), reader.GetBoolean(4)));
                    await reader.NextResultAsync(token);
                    var groups = new Dictionary<Guid, MenuGroupDefinition>();
                    while (await reader.ReadAsync(token)) { var id = reader.GetGuid(0); groups.Add(id, new(id, reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetBoolean(4), [])); }
                    await reader.NextResultAsync(token);
                    while (await reader.ReadAsync(token)) if (groups.TryGetValue(reader.GetGuid(1), out var group)) group.Options.Add(new(reader.GetGuid(0), reader.GetString(2), reader.GetDecimal(3), reader.GetBoolean(4)));
                    return new MenuMetadata(categories, sizes, groups.Values.ToList());
                }, ct);
                return TypedResults.Ok(result);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải phân loại thực đơn."); }
        }).WithName("GetMenuMetadata").WithTags("Menu").ProducesProblem(503);
        app.MapGet("/api/menu/items", async Task<Results<Ok<IReadOnlyList<MenuItemDto>>, ProblemHttpResult>> (IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            try
            {
                var items = await procedures.QueryAsync<IReadOnlyList<MenuItemDto>>("dbo.usp_MenuCatalog_List", null, async (reader, token) =>
                {
                    var result = new Dictionary<Guid, MenuItemDto>();
                    while (await reader.ReadAsync(token))
                    {
                        var id = reader.GetGuid(0);
                        result.Add(id, new(id, reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetBoolean(4), reader.GetGuid(5), reader.GetString(6), [], []));
                    }
                    await reader.NextResultAsync(token);
                    while (await reader.ReadAsync(token))
                        if (result.TryGetValue(reader.GetGuid(1), out var item)) item.Sizes.Add(new(reader.GetGuid(0), reader.GetGuid(2), reader.GetString(3), reader.GetString(4), reader.GetDecimal(5), reader.GetBoolean(6)));
                    await reader.NextResultAsync(token);
                    var groups = new Dictionary<(Guid, Guid), MenuOptionGroupDto>();
                    while (await reader.ReadAsync(token))
                    {
                        var itemId = reader.GetGuid(0); var groupId = reader.GetGuid(1);
                        if (!result.TryGetValue(itemId, out var item)) continue;
                        if (!groups.TryGetValue((itemId, groupId), out var group))
                        {
                            group = new(groupId, reader.GetString(2), reader.GetInt32(3), reader.GetInt32(4), []);
                            groups.Add((itemId, groupId), group); item.OptionGroups.Add(group);
                        }
                        if (!reader.IsDBNull(5)) group.Options.Add(new(reader.GetGuid(5), reader.GetString(6), reader.GetDecimal(7), reader.GetBoolean(8)));
                    }
                    return result.Values.ToList();
                }, ct);
                return TypedResults.Ok(items);
            }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải thực đơn."); }
        }).WithName("GetMenuItems").WithTags("Menu").ProducesProblem(503);
        return app;
    }
}
