namespace DocKit.Features.Render;

using DocKit.Features.Render.Domain;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class RenderModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<HumanOutput>().AddSingleton<AgentOutput>();
    }
}
