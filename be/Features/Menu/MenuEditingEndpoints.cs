using System.Data;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Menu;

public sealed record UpdateMenuItem(Guid CategoryId, string Code, string Name, string? Description, bool IsActive);
public static class MenuEditingEndpoints
{
    public static IEndpointRouteBuilder MapMenuEditing(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/menu/items/{id:guid}").WithTags("Menu");
        group.MapPut("/", async Task<Results<NoContent, BadRequest, NotFound, Conflict, ProblemHttpResult>> (Guid id, UpdateMenuItem input, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (input.CategoryId == Guid.Empty || string.IsNullOrWhiteSpace(input.Code) || input.Code.Trim().Length > 50 || string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 200 || input.Description?.Length > 1000) return TypedResults.BadRequest();
            try {
                var changed = await db.QueryAsync("dbo.usp_MenuItem_Update", p => { p.Add("@id", SqlDbType.UniqueIdentifier).Value=id; p.Add("@category", SqlDbType.UniqueIdentifier).Value=input.CategoryId; p.Add("@code",SqlDbType.NVarChar,50).Value=input.Code.Trim(); p.Add("@name",SqlDbType.NVarChar,200).Value=input.Name.Trim(); p.Add("@description",SqlDbType.NVarChar,1000).Value=(object?)input.Description?.Trim() ?? DBNull.Value; p.Add("@active",SqlDbType.Bit).Value=input.IsActive; }, async (reader, token) => await reader.ReadAsync(token) ? reader.GetInt32(0) : 0, ct);
                return changed == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
            } catch (SqlException ex) when (ex.Number is 2601 or 2627) { return TypedResults.Conflict(); }
            catch (SqlException ex) when (ex.Number == 51181) { return TypedResults.BadRequest(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode:503,title:"Không thể cập nhật món."); }
        }).WithName("UpdateMenuItem");
        group.MapGet("/image", async Task<IResult> (Guid id, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            try {
                var image = await db.QueryAsync("dbo.usp_MenuItemImage_Get", p => p.Add("@item",SqlDbType.UniqueIdentifier).Value=id, async (reader, token) => await reader.ReadAsync(token) ? (reader.GetString(0), (byte[])reader.GetValue(1)) : ((string, byte[])?)null, ct);
                if (image is null) return Results.NotFound();
                context.Response.Headers.CacheControl="private, no-cache"; context.Response.Headers.XContentTypeOptions="nosniff";
                return Results.File(image.Value.Item2, image.Value.Item1);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tải ảnh."); }
        }).WithName("GetMenuItemImage");
        group.MapPut("/image", async Task<IResult> (Guid id, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (context.Request.ContentLength is null or <= 0 or > 3_000_000) return Results.BadRequest(new { title="Ảnh phải nhỏ hơn 3 MB." });
            using var buffer = new MemoryStream(); await context.Request.Body.CopyToAsync(buffer,ct); var data=buffer.ToArray();
            if (data.Length != context.Request.ContentLength || data.Length < 12) return Results.BadRequest();
            string? contentType = data.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ? "image/png" : data[0]==255 && data[1]==216 && data[2]==255 ? "image/jpeg" : data.AsSpan(0,4).SequenceEqual("RIFF"u8) && data.AsSpan(8,4).SequenceEqual("WEBP"u8) ? "image/webp" : null;
            if (contentType is null || !string.Equals(context.Request.ContentType,contentType,StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { title="Chỉ hỗ trợ ảnh PNG, JPEG hoặc WebP." });
            try { await using var connection=await db.OpenConnectionAsync(ct); await using var command=db.CreateCommand("dbo.usp_MenuItemImage_Set",connection); command.Parameters.Add("@item",SqlDbType.UniqueIdentifier).Value=id; command.Parameters.Add("@type",SqlDbType.VarChar,30).Value=contentType; command.Parameters.Add("@data",SqlDbType.VarBinary,-1).Value=data; await command.ExecuteNonQueryAsync(ct); return Results.NoContent(); }
            catch(SqlException ex) when (ex.Number==51180) { return Results.NotFound(); }
            catch(Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể lưu ảnh."); }
        }).WithName("SetMenuItemImage");
        group.MapDelete("/image", async Task<IResult> (Guid id, IStoredProcedureExecutor db, CancellationToken ct) => {
            try { await using var connection=await db.OpenConnectionAsync(ct); await using var command=db.CreateCommand("dbo.usp_MenuItemImage_Delete",connection); command.Parameters.Add("@item",SqlDbType.UniqueIdentifier).Value=id; await command.ExecuteNonQueryAsync(ct); return Results.NoContent(); }
            catch(Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể xóa ảnh."); }
        }).WithName("DeleteMenuItemImage");
        return app;
    }
}
