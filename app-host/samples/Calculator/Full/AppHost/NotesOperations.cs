namespace Calculator.Full;

using AppHosting;
using Calculator.Core;

// Attributes on a class that the app owns. The scope gives the instance.
[Operations("notes")]
public sealed class NotesOperations(NoteBook book) {
    [Operation("Adds a note.")]
    public Note Add(string text, string[]? tags = null) => book.Add(text, tags);

    [Operation("Lists the notes.")]
    public async Task<IReadOnlyList<Note>> ListAsync(CancellationToken ct) {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return book.All();
    }
}
