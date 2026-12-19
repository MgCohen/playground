namespace Calculator;

// A plain library: it does not know AppHost.
public sealed class Calculator {
    readonly object gate = new();
    readonly List<double> history = [];

    public IReadOnlyList<double> History {
        get {
            lock (gate) {
                return [.. history];
            }
        }
    }

    public double Add(double a, double b) => Keep(a + b);

    public double Subtract(double a, double b) => Keep(a - b);

    public double Divide(double a, double b) => b == 0 ? throw new DivideByZeroException("Division by zero.") : Keep(a / b);

    double Keep(double result) {
        lock (gate) {
            history.Add(result);
        }
        return result;
    }
}

public sealed record Note(int Id, string Text, string[] Tags);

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
