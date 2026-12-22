using AppHosting;
using Calculator.Full;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Full use: your own app class (CalculatorApp), plus a change to the builder.
return await AppBuilder<CalculatorApp>.Create(args)
    .WithServices(services => services.AddLogging(logs => logs.AddConsole(console => console.LogToStandardErrorThreshold = LogLevel.Trace)))
    .Run();
