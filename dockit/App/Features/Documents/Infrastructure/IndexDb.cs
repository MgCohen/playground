namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Infrastructure;
using Microsoft.Data.Sqlite;

public sealed class IndexDb : IDisposable {
    readonly SqliteConnection connection;
    SqliteTransaction? transaction;

    public IndexDb(StoreFolder folder) {
        connection = new SqliteConnection($"Data Source={Path.Combine(folder.Path, ".index.db")};Pooling=False");
        connection.Open();
    }

    public void Dispose() => connection.Dispose();

    public void InTransaction(Action work) {
        using var started = transaction = connection.BeginTransaction();
        try {
            work();
            started.Commit();
        } finally {
            transaction = null;
        }
    }

    public void Exec(string sql, params (string, object?)[] args) {
        using var command = Command(sql, args);
        command.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params (string, object?)[] args) {
        using var command = Command(sql, args);
        return command.ExecuteScalar() is var value && value is DBNull ? null : value;
    }

    public List<T> Rows<T>(string sql, Func<SqliteDataReader, T> map, params (string, object?)[] args) {
        using var command = Command(sql, args);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read()) {
            rows.Add(map(reader));
        }
        return rows;
    }

    SqliteCommand Command(string sql, (string, object?)[] args) {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        foreach (var (name, value) in args) {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return command;
    }
}
