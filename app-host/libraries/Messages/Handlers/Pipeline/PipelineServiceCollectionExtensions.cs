namespace Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TypeScan;
using Messages.Contracts;

public static class PipelineServiceCollectionExtensions {
    public static IServiceCollection AddPipeline(this IServiceCollection services, PipelineBuilder builder) {
        if (builder is null) {
            throw new ArgumentNullException(nameof(builder));
        }
        var definition = builder.Definition();
        if (!MessageTypes.IsMessage(definition.Message)) {
            throw new ArgumentException(
                $"{definition.Message.FullName} is not a message, so it has no pipeline on the bus. "
                + "A pipeline type implements IMessage, or it is an open generic message type, for example ICommand<>.",
                nameof(builder));
        }
        if (services.Any(d => d.ImplementationInstance is PipelineDefinition other && other.SameTargetAs(definition))) {
            throw new InvalidOperationException(
                $"Two pipelines are registered for {definition.Message.FullName} with the same filters, "
                + "so each behaviour of one matches the other in the same way. "
                + "Give the second pipeline a narrower message type, or other filters with Where or Filter. "
                + "AcrossScopes() is not a filter.");
        }
        services.AddSingleton(definition);
        services.AddBus();
        return services;
    }

    // True if the services already have a pipeline for this message type.
    public static bool HasPipeline(this IServiceCollection services, Type message) =>
        services.Any(d => d.ImplementationInstance is PipelineDefinition definition && definition.Message == message);

    public static IServiceCollection StopOnThrow(this IServiceCollection services, ThrowStop throwStop) {
        SettingsOf(services).ThrowStop = throwStop;
        return services.AddBus();
    }

    public static IServiceCollection AddDefaultPipeline(this IServiceCollection services, PipelineBuilder builder) {
        var definition = (builder ?? throw new ArgumentNullException(nameof(builder))).Definition();
        if (definition.Message != typeof(IMessage)) {
            throw new ArgumentException(
                $"The default pipeline takes each message, so its type is IMessage, not {definition.Message.FullName}. "
                + "Use new PipelineBuilder<IMessage>().",
                nameof(builder));
        }
        var settings = SettingsOf(services);
        settings.DefaultPipeline = definition;
        settings.WithoutDefaultPipeline = false;
        return services.AddBus();
    }

    public static IServiceCollection WithoutDefaultPipeline(this IServiceCollection services) {
        var settings = SettingsOf(services);
        settings.DefaultPipeline = null;
        settings.WithoutDefaultPipeline = true;
        return services.AddBus();
    }

    static BusSettings SettingsOf(IServiceCollection services) {
        if (services.Select(d => d.ImplementationInstance).OfType<BusSettings>().FirstOrDefault() is { } found) {
            return found;
        }
        var settings = new BusSettings();
        services.AddSingleton(settings);
        return settings;
    }

    public static IServiceCollection AddBus(this IServiceCollection services) {
        SettingsOf(services);
        services.TryAddSingleton(provider => new Pipelines(
            provider, provider.GetServices<PipelineDefinition>(), provider.GetRequiredService<BusSettings>()));
        services.TryAddScoped<ScopeContext>();
        services.TryAddScoped(provider => new Bus(
            provider, provider.GetRequiredService<Pipelines>(), provider.GetRequiredService<ScopeContext>()));
        services.TryAddScoped<IBus>(provider => provider.GetRequiredService<Bus>());
        if (services.Any(d => !d.IsKeyedService && d.ImplementationInstance is TypesOf)) {
            services.AddTypesOf(typeof(Validator<>));
            services.AddTypesOf(typeof(BeforeHook<>));
            services.AddTypesOf(typeof(AfterHook<>));
        }
        return services;
    }
}
