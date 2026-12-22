using System.Data;
using System.Security.Claims;
using System.Text.Json;
using be.Features.Auth;
using be.Features.Inventory;
using be.Features.Sales;
using be.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace be.Features.Staff;

public sealed record StaffRoleDefinition(Guid Id, string Code, string Name);
public sealed record CreateStaff(string UserName, string DisplayName, string Password, List<string> Roles);
public sealed record UpdateStaff(string DisplayName, bool IsActive, List<string> Roles);
public sealed record StaffSaved(Guid Id);
public sealed record PermissionDefinition(Guid Id, string Code, string Name);
public sealed record RoleWithPermissions(Guid Id, string Code, string Name, List<string> Permissions);
public sealed record RoleCatalog(IReadOnlyList<RoleWithPermissions> Roles, IReadOnlyList<PermissionDefinition> Permissions);
public sealed record CreateRole(string Code, string Name, List<string> Permissions);
public sealed record UpdateRole(string Name, List<string> Permissions);

public static class StaffCommands
{
    public static IEndpointRouteBuilder MapStaffCommands(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/staff").WithTags("Staff").RequireAuthorization();
        group.MapGet("/roles", async (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "staff.manage", ct)) return Results.Forbid();
                var roles = await db.QueryAsync("dbo.usp_StaffRoles_List", null, async (reader, token) => { var list = new List<StaffRoleDefinition>(); while (await reader.ReadAsync(token)) list.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2))); return list; }, ct);
                return Results.Ok(roles);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể tải vai trò."); }
        }).WithName("GetStaffRoles").Produces<List<StaffRoleDefinition>>(200).Produces(403).ProducesProblem(503);
        group.MapPost("/", async (CreateStaff input, HttpContext context, IStoredProcedureExecutor db, IPasswordHasher<AuthUser> hasher, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest" || string.IsNullOrWhiteSpace(input.UserName) || input.UserName.Trim().Length > 100 || string.IsNullOrWhiteSpace(input.DisplayName) || input.DisplayName.Trim().Length > 200 || input.Password is null || input.Password.Length is < 8 or > 1024 || !ValidRoles(input.Roles)) return Results.BadRequest();
            var id = Guid.NewGuid(); var user = new AuthUser(id, input.UserName.Trim(), input.DisplayName.Trim(), null, true);
            return await Save(context, db, id, user.UserName, user.DisplayName, hasher.HashPassword(user, input.Password), true, input.Roles, ct);
        }).WithName("CreateStaff").Produces<StaffSaved>(200).Produces(400).Produces(403).Produces(409).ProducesProblem(503);
        group.MapPut("/{id:guid}", async (Guid id, UpdateStaff input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest" || id == Guid.Empty || string.IsNullOrWhiteSpace(input.DisplayName) || input.DisplayName.Trim().Length > 200 || !ValidRoles(input.Roles)) return Results.BadRequest();
            return await Save(context, db, id, "", input.DisplayName.Trim(), null, input.IsActive, input.Roles, ct);
        }).WithName("UpdateStaff").Produces<StaffSaved>(200).Produces(400).Produces(403).Produces(409).ProducesProblem(503);
        group.MapGet("/role-permissions", async (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            try {
                if (!await SalesEndpoints.HasPermission(context, db, "staff.manage", ct)) return Results.Forbid();
                var result = await db.QueryAsync("dbo.usp_RolePermissions_List", null, async (reader, token) => {
                    var roles = new Dictionary<Guid, RoleWithPermissions>();
                    while (await reader.ReadAsync(token)) { var id = reader.GetGuid(0); if (!roles.TryGetValue(id, out var role)) { role = new(id, reader.GetString(1), reader.GetString(2), []); roles.Add(id, role); } if (!reader.IsDBNull(3)) role.Permissions.Add(reader.GetString(3)); }
                    await reader.NextResultAsync(token); var permissions = new List<PermissionDefinition>(); while (await reader.ReadAsync(token)) permissions.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
                    return new RoleCatalog(roles.Values.ToList(), permissions);
                }, ct); return Results.Ok(result);
            } catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể tải quyền và vai trò."); }
        }).WithName("GetRolePermissions").Produces<RoleCatalog>(200).Produces(403).ProducesProblem(503);
        group.MapPost("/roles", async (CreateRole input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest" || string.IsNullOrWhiteSpace(input.Code) || input.Code.Trim().Length > 50 || string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 100 || !ValidPermissions(input.Permissions)) return Results.BadRequest();
            return await SaveRole(context, db, Guid.NewGuid(), input.Code.Trim(), input.Name.Trim(), input.Permissions, true, ct);
        }).WithName("CreateRole").Produces<StaffSaved>(200).Produces(400).Produces(403).Produces(409).ProducesProblem(503);
        group.MapPut("/roles/{id:guid}", async (Guid id, UpdateRole input, HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest" || id == Guid.Empty || string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 100 || !ValidPermissions(input.Permissions)) return Results.BadRequest();
            return await SaveRole(context, db, id, "", input.Name.Trim(), input.Permissions, false, ct);
        }).WithName("UpdateRole").Produces<StaffSaved>(200).Produces(400).Produces(403).Produces(409).ProducesProblem(503);
        return app;
    }
    private static bool ValidPermissions(List<string>? permissions) => permissions is { Count: <= 100 } && permissions.All(p => !string.IsNullOrWhiteSpace(p) && p.Length <= 100) && permissions.Distinct(StringComparer.OrdinalIgnoreCase).Count() == permissions.Count;
    private static async Task<IResult> SaveRole(HttpContext context, IStoredProcedureExecutor db, Guid id, string code, string name, List<string> permissions, bool create, CancellationToken ct)
    {
        try {
            if (!await SalesEndpoints.HasPermission(context, db, "staff.manage", ct)) return Results.Forbid();
            await using var connection = await db.OpenConnectionAsync(ct); await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct); await using var command = db.CreateCommand("dbo.usp_Role_Save", connection, tx);
            command.Parameters.AddWithValue("@id", id); command.Parameters.AddWithValue("@code", code); command.Parameters.AddWithValue("@name", name); command.Parameters.AddWithValue("@create", create); command.Parameters.Add("@permissions", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(permissions);
            await command.ExecuteNonQueryAsync(ct); await tx.CommitAsync(ct); return Results.Ok(new StaffSaved(id));
        } catch (SqlException ex) when (ex.Number is 51162 or 51163 or 51164) { return Results.BadRequest(new { title = ex.Number == 51163 ? "Cần giữ ít nhất một quản trị viên hoạt động." : "Vai trò hoặc quyền không hợp lệ." }); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Results.Conflict(new { title = "Mã vai trò đã tồn tại." }); }
        catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể lưu vai trò." ); }
    }
    private static bool ValidRoles(List<string>? roles) => roles is { Count: > 0 and <= 20 } && roles.All(r => !string.IsNullOrWhiteSpace(r) && r.Length <= 50) && roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() == roles.Count;
    private static async Task<IResult> Save(HttpContext context, IStoredProcedureExecutor db, Guid id, string username, string display, string? hash, bool active, List<string> roles, CancellationToken ct)
    {
        try {
            if (!await SalesEndpoints.HasPermission(context, db, "staff.manage", ct) || !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Forbid();
            await using var connection = await db.OpenConnectionAsync(ct); await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await using var command = db.CreateCommand("dbo.usp_Staff_Save", connection, tx);
            command.Parameters.AddWithValue("@id", id); command.Parameters.AddWithValue("@username", username); command.Parameters.AddWithValue("@display", display); command.Parameters.AddWithValue("@password", (object?)hash ?? DBNull.Value); command.Parameters.AddWithValue("@active", active); command.Parameters.Add("@roles", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(roles); command.Parameters.AddWithValue("@actor", actor);
            await command.ExecuteNonQueryAsync(ct); await tx.CommitAsync(ct); return Results.Ok(new StaffSaved(id));
        } catch (SqlException ex) when (ex.Number is 51161 or 51162 or 51163) { return Results.BadRequest(new { title = ex.Number == 51161 ? "Không thể sửa tài khoản đang đăng nhập." : ex.Number == 51163 ? "Cần giữ ít nhất một quản trị viên hoạt động." : "Thông tin tài khoản hoặc vai trò không hợp lệ." }); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Results.Conflict(new { title = "Tên đăng nhập đã tồn tại." }); }
        catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể lưu nhân viên."); }
    }
}
