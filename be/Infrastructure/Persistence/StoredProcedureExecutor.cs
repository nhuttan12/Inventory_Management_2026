using System.Data;
using be.Features.Inventory;
using Microsoft.Data.SqlClient;

namespace be.Infrastructure.Persistence;

public sealed class StoredProcedureExecutor(IConfiguration configuration) : IStoredProcedureExecutor
{
    public async Task<SqlConnection> OpenConnectionAsync(CancellationToken ct)
    {
        var connectionString = configuration.GetConnectionString("Inventory");
        if (string.IsNullOrWhiteSpace(connectionString)) throw new InventoryConfigurationException();
        var connection = new SqlConnection(connectionString);
        try { await connection.OpenAsync(ct); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }
    public SqlCommand CreateCommand(string name, SqlConnection connection, SqlTransaction? transaction = null) =>
        new(name, connection, transaction) { CommandType = CommandType.StoredProcedure };
    public async Task<T> QueryAsync<T>(string name, Action<SqlParameterCollection>? parameters, Func<SqlDataReader, CancellationToken, Task<T>> read, CancellationToken ct)
    {
        await using var connection = await OpenConnectionAsync(ct);
        await using var command = CreateCommand(name, connection);
        parameters?.Invoke(command.Parameters);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await read(reader, ct);
    }
}
