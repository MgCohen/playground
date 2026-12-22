namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// One step of the composition, after the composition of the app. For a custom builder or a test.
public interface ICompositionStep {
    void Apply(AppComposition composition);
}
