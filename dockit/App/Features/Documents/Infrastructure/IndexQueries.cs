namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Domain;
using System.Globalization;
using System.Text;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;
using Microsoft.Data.Sqlite;

public sealed class IndexQueries(SqliteIndex index, ILibrary library) {
    static readonly string[] Operators = ["=", "!=", "<", ">", "<=", ">="];

    public List<string> FindByTitle(string title) =>
        index.Db.Rows("SELECT id FROM docs WHERE title=$t COLLATE NOCASE", r => r.GetString(0), ("$t", title));

    public object? Stored(string id, string template, string propId) =>
        index.Db.Scalar($"SELECT \"{propId}\" FROM \"{SqliteIndex.Table(template)}\" WHERE id=$id", ("$id", id));

    public List<RefRow> Backlinks(string id) =>
        index.Db.Rows(
            "SELECT src, field, dst, dst_prop, kind FROM refs WHERE dst=$id ORDER BY src, field", Ref, ("$id", id));

    public List<Dictionary<string, object?>> View(
        string templateId, IEnumerable<Filter> filters, string? sort, bool desc, int limit) {
        var template = library.Template(templateId);
        var sql = new StringBuilder($"SELECT * FROM \"{SqliteIndex.Table(template.Id)}\" WHERE 1=1");
        var args = new List<(string, object?)>();
        foreach (var filter in filters) {
            if (!Operators.Contains(filter.Op)) {
                throw new DocKitException($"Unknown operator '{filter.Op}'.");
            }
            sql.Append($" AND \"{Column(template, filter.Prop)}\" {filter.Op} $w{args.Count}");
            var number = double.TryParse(filter.Value, CultureInfo.InvariantCulture, out var parsed);
            args.Add(($"$w{args.Count}", number ? parsed : filter.Value));
        }
        if (sort is not null) {
            sql.Append($" ORDER BY \"{Column(template, sort)}\" {(desc ? "DESC" : "ASC")}, title");
        }
        sql.Append($" LIMIT {limit}");
        return index.Db.Rows(sql.ToString(), Row, [.. args]);
    }

    static string Column(TemplateDef template, string prop) => prop == "title"
        ? "title"
        : template.Prop(prop)?.Id ?? throw new DocKitException($"'{prop}' is not a property of '{template.Id}'.");

    static Dictionary<string, object?> Row(SqliteDataReader reader) =>
        Enumerable.Range(0, reader.FieldCount)
            .ToDictionary(reader.GetName, c => reader.IsDBNull(c) ? null : reader.GetValue(c));

    static RefRow Ref(SqliteDataReader reader) => new(reader.GetString(0), reader.GetString(1), reader.GetString(2),
        reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4));
}
