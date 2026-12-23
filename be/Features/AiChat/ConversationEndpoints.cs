using System.Data;
using System.Security.Claims;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace be.Features.AiChat;

public sealed record ConversationDto(Guid Id, string? Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record ConversationMessageDto(Guid Id, string Role, string Content, DateTimeOffset CreatedAt);
public static class ConversationEndpoints
{
    public static IEndpointRouteBuilder MapConversations(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chat/sessions").WithTags("AI Chat");
        group.MapGet("/", async Task<IResult> (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var user)) return Results.Unauthorized();
            try { var rows = await db.QueryAsync("dbo.usp_ChatSessions_List", p => p.Add("@user", SqlDbType.UniqueIdentifier).Value=user, async (r, token) => { var items = new List<ConversationDto>(); while (await r.ReadAsync(token)) items.Add(new(r.GetGuid(0),r.IsDBNull(1) ? null : r.GetString(1),r.GetFieldValue<DateTimeOffset>(2),r.GetFieldValue<DateTimeOffset>(3))); return items; },ct); return Results.Ok(rows); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tải cuộc hội thoại."); }
        }).WithName("ListConversations").Produces<List<ConversationDto>>(200).ProducesProblem(503);
        group.MapPost("/", async Task<IResult> (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var user)) return Results.Unauthorized();
            var id=Guid.NewGuid();
            try { var count=await db.QueryAsync("dbo.usp_ChatSession_Create",p=>{p.Add("@id",SqlDbType.UniqueIdentifier).Value=id;p.Add("@user",SqlDbType.UniqueIdentifier).Value=user;},async (r,token)=>await r.ReadAsync(token)?r.GetInt32(0):0,ct); return count==0 ? Results.Unauthorized() : Results.Ok(new { id }); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tạo cuộc hội thoại."); }
        }).WithName("CreateConversation").Produces(200).ProducesProblem(503);
        group.MapGet("/{id:guid}/messages", async Task<IResult> (Guid id, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) => {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var user)) return Results.Unauthorized();
            try { var rows=await db.QueryAsync("dbo.usp_ChatMessages_List",p=>{p.Add("@user",SqlDbType.UniqueIdentifier).Value=user;p.Add("@session",SqlDbType.UniqueIdentifier).Value=id;},async (r,token)=>{var items=new List<ConversationMessageDto>();while(await r.ReadAsync(token))items.Add(new(r.GetGuid(0),r.GetString(1),r.GetString(2),r.GetFieldValue<DateTimeOffset>(3)));return items;},ct); return Results.Ok(rows); }
            catch (SqlException ex) when(ex.Number==51210) { return Results.NotFound(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode:503,title:"Không thể tải tin nhắn."); }
        }).WithName("ListConversationMessages").Produces<List<ConversationMessageDto>>(200).Produces(404).ProducesProblem(503);
        return app;
    }
}
