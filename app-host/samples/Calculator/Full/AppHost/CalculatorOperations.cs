namespace Calculator.Full;

using System.ComponentModel;
using AppHosting;
using Messages.Contracts;
using Calculator.Core;

// A hand-written descriptor: it binds operations to the methods of the library.
public sealed class CalculatorOperations : IOperationSource {
    public void Describe(OperationSet set) => set
        .Add("calc/add", "Adds two numbers.", (Calculator calculator, [Description("The first number.")] double a, double b) => calculator.Add(a, b))
        .Add("calc/subtract", "Subtracts b from a.", (Calculator calculator, double a, double b) => calculator.Subtract(a, b))
        .Add("calc/divide", "Divides a by b.", (Calculator calculator, double a, double b) => calculator.Divide(a, b))
        .Add("calc/history", "Shows the results so far.", (Calculator calculator) => calculator.History, Effect.Read);
}
