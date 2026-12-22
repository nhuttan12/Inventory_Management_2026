using System.Data;
using System.Security.Claims;
using be.Features.Inventory;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Staff;

public sealed record StaffRoleDto(string Code, string Name);
public sealed record StaffDto(Guid Id, string UserName, string DisplayName, bool IsActive, List<StaffRoleDto> Roles);

public static class StaffEndpoints
{
    public static IEndpointRouteBuilder MapStaff(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/staff", async Task<Results<Ok<IReadOnlyList<StaffDto>>, UnauthorizedHttpResult, ForbidHttpResult, ProblemHttpResult>> (HttpContext context, IStoredProcedureExecutor procedures, CancellationToken ct) =>
        {
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return TypedResults.Unauthorized();
            try
            {
                var staff = await procedures.QueryAsync<IReadOnlyList<StaffDto>>("dbo.usp_Staff_List", p => p.Add("@requestUserId", SqlDbType.UniqueIdentifier).Value = userId, async (reader, token) =>
                {
                    var result = new Dictionary<Guid, StaffDto>();
                    while (await reader.ReadAsync(token))
                    {
                        var id = reader.GetGuid(0);
                        if (!result.TryGetValue(id, out var item)) { item = new(id, reader.GetString(1), reader.GetString(2), reader.GetBoolean(3), []); result.Add(id, item); }
                        if (!reader.IsDBNull(4)) item.Roles.Add(new(reader.GetString(4), reader.GetString(5)));
                    }
                    return result.Values.ToList();
                }, ct);
                return TypedResults.Ok(staff);
            }
            catch (SqlException ex) when (ex.Number == 51010) { return TypedResults.Forbid(); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể tải danh sách nhân viên."); }
        }).WithName("GetStaff").WithTags("Staff").RequireAuthorization().ProducesProblem(503);
        return app;
    }
}
