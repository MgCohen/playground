namespace DocKit.Features.Library;

using DocKit.Features.Library.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class LibraryModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<LibraryFiles>();
    }
}
