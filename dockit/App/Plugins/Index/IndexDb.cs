using DocKit.Plugins.Store;
using Microsoft.Data.Sqlite;

namespace DocKit.Plugins.Index;

// The SQLite file of the index (store/.index.db) and small helpers for SQL.
// The index is a cache of the JSON files. A rebuild makes it again.
public sealed class IndexDb : IDisposable
{
    readonly SqliteConnection connection;
    SqliteTransaction? transaction;

    public IndexDb(StoreFolder folder)
    {
        connection = new SqliteConnection($"Data Source={Path.Combine(folder.Path, ".index.db")};Pooling=False");
        connection.Open();
    }

    public void Dispose() => connection.Dispose();

    // Runs the work in one transaction. All SQL in the work uses it.
    public void InTransaction(Action work)
    {
        using var tx = transaction = connection.BeginTransaction();
        try { work(); tx.Commit(); }
        finally { transaction = null; }
    }

    public void Exec(string sql, params (string, object?)[] args)
    {
        using var cmd = Command(sql, args);
        cmd.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params (string, object?)[] args)
    {
        using var cmd = Command(sql, args);
        return cmd.ExecuteScalar() is var v && v is DBNull ? null : v;
    }

    public List<T> Rows<T>(string sql, Func<SqliteDataReader, T> map, params (string, object?)[] args)
    {
        using var cmd = Command(sql, args);
        using var r = cmd.ExecuteReader();
        var rows = new List<T>();
        while (r.Read()) rows.Add(map(r));
        return rows;
    }

    SqliteCommand Command(string sql, (string, object?)[] args)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = transaction;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }
}
