using Microsoft.Data.SqlClient;

namespace be.Infrastructure.Persistence;

public interface IStoredProcedureExecutor
{
    Task<T> QueryAsync<T>(string name, Action<SqlParameterCollection>? parameters, Func<SqlDataReader, CancellationToken, Task<T>> read, CancellationToken ct);
    Task<SqlConnection> OpenConnectionAsync(CancellationToken ct);
    SqlCommand CreateCommand(string name, SqlConnection connection, SqlTransaction? transaction = null);
}
