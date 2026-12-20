namespace DocKit.Plugins.Cli;

using DocKit.Plugins.Cli.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class CliPlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton(provider => StoreFolder.Of(provider.GetService<HostArguments>()?["store"]));
    }
}
