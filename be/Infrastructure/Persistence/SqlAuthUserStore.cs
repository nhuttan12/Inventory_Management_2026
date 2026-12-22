using be.Features.Auth;
using System.Data;

namespace be.Infrastructure.Persistence;

public sealed class SqlAuthUserStore(IStoredProcedureExecutor procedures) : IAuthUserStore
{
    public Task<AuthUser?> FindByNameAsync(string userName, CancellationToken ct) => FindAsync("UserName", userName, ct);
    public Task<AuthUser?> FindByIdAsync(Guid id, CancellationToken ct) => FindAsync("Id", id, ct);
    private Task<AuthUser?> FindAsync(string column, object value, CancellationToken ct) => procedures.QueryAsync<AuthUser?>("dbo.usp_AuthUser_Find", parameters =>
    {
        if (column == "Id") parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = value;
        else parameters.Add("@userName", SqlDbType.NVarChar, 100).Value = value;
    }, async (reader, token) => await reader.ReadAsync(token) ? new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetBoolean(4)) : null, ct);
}
