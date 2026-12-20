using AppHosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Minimal use: the manifest, plus one change to the builder. No class of your own.
// The change: write the logs to the standard error, so that they do not mix with the output of the host.
return await AppBuilder.Create(args)
    .WithServices(services => services.AddLogging(logs => logs.AddConsole(console => console.LogToStandardErrorThreshold = LogLevel.Trace)))
    .Run();
