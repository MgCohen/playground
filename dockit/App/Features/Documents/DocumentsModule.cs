namespace DocKit.Features.Documents;

using DocKit.Features.Documents.Domain;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class DocumentsModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<PropValues>().AddSingleton<SlotWriter>().AddSingleton<DocumentChanges>();
    }
}
