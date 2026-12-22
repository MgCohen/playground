namespace Calculator.Core;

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
