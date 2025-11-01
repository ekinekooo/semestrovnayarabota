using Npgsql;
using System.Data;

namespace Orm;

public class Db : IDisposable
{
    private readonly NpgsqlConnection _conn;
    public Db(string cs) { _conn = new NpgsqlConnection(cs); _conn.Open(); }

    public async Task<int> ExecAsync(string sql, Dictionary<string, object>? p = null)
    {
        using var cmd = new NpgsqlCommand(sql, _conn);
        if (p != null) foreach (var kv in p) cmd.Parameters.AddWithValue(kv.Key, kv.Value ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IDataReader> QueryAsync(string sql, Dictionary<string, object>? p = null)
    {
        var cmd = new NpgsqlCommand(sql, _conn);
        if (p != null) foreach (var kv in p) cmd.Parameters.AddWithValue(kv.Key, kv.Value ?? DBNull.Value);
        return await cmd.ExecuteReaderAsync();
    }

    public void Dispose() => _conn.Dispose();
}
