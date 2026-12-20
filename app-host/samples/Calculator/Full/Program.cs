using AppHosting;
using Calculator.Full;
using Microsoft.Extensions.DependencyInjection;

// Full use: your own app class (CalculatorApp) and a change to the builder.
return await AppEntry.Run<CalculatorApp>(args, builder => builder.WithServices(services => services.AddAudit()));
