using System.Data;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Settings;
public sealed record ShopSettingsDto(string ShopName, string? Phone, string? Address);
public static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettings(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/settings").WithTags("Settings");
        group.MapGet("/shop",async Task<Results<Ok<ShopSettingsDto>,ProblemHttpResult>> (IStoredProcedureExecutor db,CancellationToken ct) => {
            try { var value=await db.QueryAsync("dbo.usp_ShopSettings_Get",null,async (reader,token) => await reader.ReadAsync(token) ? new ShopSettingsDto(reader.GetString(0),reader.IsDBNull(1)?null:reader.GetString(1),reader.IsDBNull(2)?null:reader.GetString(2)) : null,ct); return value is null ? TypedResults.Problem(statusCode:503,title:"Chưa có thông tin quán.") : TypedResults.Ok(value); }
            catch(Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode:503,title:"Không thể tải thông tin quán."); }
        }).WithName("GetShopSettings");
        group.MapPut("/shop",async Task<Results<NoContent,BadRequest,ProblemHttpResult>> (ShopSettingsDto input,IStoredProcedureExecutor db,CancellationToken ct) => {
            if(string.IsNullOrWhiteSpace(input.ShopName)||input.ShopName.Trim().Length>200||input.Phone?.Length>50||input.Address?.Length>500) return TypedResults.BadRequest();
            try { await using var conn=await db.OpenConnectionAsync(ct); await using var cmd=db.CreateCommand("dbo.usp_ShopSettings_Update",conn); cmd.Parameters.Add("@name",SqlDbType.NVarChar,200).Value=input.ShopName.Trim(); cmd.Parameters.Add("@phone",SqlDbType.NVarChar,50).Value=(object?)input.Phone?.Trim()??DBNull.Value; cmd.Parameters.Add("@address",SqlDbType.NVarChar,500).Value=(object?)input.Address?.Trim()??DBNull.Value; await cmd.ExecuteNonQueryAsync(ct); return TypedResults.NoContent(); }
            catch(Exception ex) when(ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode:503,title:"Không thể lưu thông tin quán."); }
        }).WithName("UpdateShopSettings");
        return app;
    }
}
