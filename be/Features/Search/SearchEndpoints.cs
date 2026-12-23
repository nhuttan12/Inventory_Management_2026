using System.Data;
using be.Features.Inventory;
using be.Infrastructure.Authorization;
using be.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace be.Features.Search;
public sealed record SearchResult(string Kind, Guid Id, string Code, string Name);
public static class SearchEndpoints
{
    public static IEndpointRouteBuilder MapSearch(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/search", async Task<IResult> (string? q, HttpContext context, IPermissionChecker permissions, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length > 100) return Results.BadRequest();
            try {
                var inventory=await permissions.HasPermission(context,"inventory.read",ct); var menu=await permissions.HasPermission(context,"menu.read",ct); var sales=await permissions.HasPermission(context,"sales.read",ct);
                if (!inventory && !menu && !sales) return Results.Forbid();
                var results=await db.QueryAsync("dbo.usp_GlobalSearch",p=>{p.Add("@query",SqlDbType.NVarChar,100).Value=q.Trim();p.Add("@inventory",SqlDbType.Bit).Value=inventory;p.Add("@menu",SqlDbType.Bit).Value=menu;p.Add("@sales",SqlDbType.Bit).Value=sales;},async (r,token)=>{var list=new List<SearchResult>();while(await r.ReadAsync(token))list.Add(new(r.GetString(0),r.GetGuid(1),r.GetString(2),r.GetString(3)));return list;},ct);
                return Results.Ok(results);
            } catch(Exception ex) when(ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tìm kiếm dữ liệu."); }
        }).WithName("GlobalSearch").WithTags("Search").RequireAuthorization().Produces<List<SearchResult>>(200).Produces(400).Produces(401).Produces(403).ProducesProblem(503);
        return app;
    }
}
