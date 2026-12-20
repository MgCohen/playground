using System.Security.Cryptography;
using System.Text;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// Finds a stale index at start: a file that changed, moved or was deleted outside DocKit,
// or a template that changed (Q9 default: check file times at start).
public sealed class Freshness(IndexDb db, LibraryFiles library, DocumentFiles files)
{
    public bool IsStale()
    {
        if (db.Scalar("SELECT value FROM meta WHERE key='templates'") as string != TemplatesHash()) return true;
        var indexed = db.Rows("SELECT path, mtime FROM docs", r => (r.GetString(0), r.GetInt64(1))).ToHashSet();
        var current = files.Files().Select(f => (Path.GetFullPath(f), File.GetLastWriteTimeUtc(f).Ticks)).ToHashSet();
        return !indexed.SetEquals(current);
    }

    public void MarkFresh() => db.Exec("INSERT OR REPLACE INTO meta VALUES('templates', $h)", ("$h", TemplatesHash()));

    string TemplatesHash()
    {
        var text = string.Join("\n", library.Templates.Values.OrderBy(t => t.Id).Select(JsonText.Write));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
