namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// A default that the app removed (AppComposition.Without...). The builder reads these after the app steps.
sealed record DefaultChoice(string Removed) {
    public const string Messages = "messages";
    public const string Descriptors = "descriptors";

    public static bool IsRemoved(IServiceCollection services, string name) =>
        services.Any(d => d.ImplementationInstance is DefaultChoice choice && choice.Removed == name);
}
