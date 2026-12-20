namespace Calculator.Core;

public sealed class NoteBook {
    readonly object gate = new();
    readonly List<Note> notes = [];

    public Note Add(string text, string[]? tags = null) {
        lock (gate) {
            var note = new Note(notes.Count + 1, text, tags ?? []);
            notes.Add(note);
            return note;
        }
    }

    public IReadOnlyList<Note> All() {
        lock (gate) {
            return [.. notes];
        }
    }
}
