namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Features.Documents.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class DocumentRepository(DocumentFolder folder, SqliteIndex index) : IRepository<Document, string> {
    readonly List<(Document Doc, bool Keep)> pending = [];

    public Task<Document?> GetAsync(string id, CancellationToken ct) => Task.FromResult(folder.Load(id));

    public Task<List<Document>> ListAsync(Func<Document, bool> where, CancellationToken ct) =>
        Task.FromResult(folder.Files().Select(DocumentFolder.Read).Where(where).ToList());

    public void Add(Document entity) => pending.Add((entity, true));

    public void Remove(Document entity) => pending.Add((entity, false));

    public Task SaveChangesAsync(CancellationToken ct) {
        foreach (var (doc, keep) in pending) {
            if (keep) {
                index.Update(doc, folder.Write(doc));
            } else {
                folder.Delete(doc.Id);
                index.Rebuild();
            }
        }
        pending.Clear();
        return Task.CompletedTask;
    }
}
