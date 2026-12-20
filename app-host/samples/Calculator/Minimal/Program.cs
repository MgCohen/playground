using AppHosting;

// Minimal use: the manifest, plus one tweak in the entry. No class of your own.
return await AppEntry.Run(args, app => app.AddOperations(set => set
    .Add("calc/twice", "Adds a number to itself.", (Calculator.Core.Calculator calculator, double a) => calculator.Add(a, a))));
