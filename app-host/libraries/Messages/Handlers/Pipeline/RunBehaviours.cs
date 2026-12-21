namespace Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Messages.Contracts;

sealed class RunBehaviours {
    RunBehaviours(List<IValidation> validators, List<IBeforeCall> beforeHooks, List<IAfterCall> afterHooks) {
        Validators = validators;
        BeforeHooks = beforeHooks;
        AfterHooks = afterHooks;
    }

    internal IReadOnlyList<IValidation> Validators { get; }

    internal IReadOnlyList<IBeforeCall> BeforeHooks { get; }

    internal IReadOnlyList<IAfterCall> AfterHooks { get; }

    internal static RunBehaviours Of(ScopeLists lists, Envelope envelope, Action<IReadOnlyList<IAfterCall>> madeAfterHooks) {
        var afterHooks = Make<IAfterCall>(lists.AfterHooks, envelope);
        madeAfterHooks(afterHooks);
        return new(Make<IValidation>(lists.Validators, envelope), Make<IBeforeCall>(lists.BeforeHooks, envelope), afterHooks);
    }

    internal static List<T> HighestFirst<T>(IEnumerable<T> behaviours) where T : IBehaviour =>
        [.. behaviours.OrderByDescending(b => b.Priority)];

    internal static T Resolve<T>(Type type, Envelope envelope) =>
        (T)ActivatorUtilities.GetServiceOrCreateInstance(envelope.Services, type);

    static List<T> Make<T>(IReadOnlyList<ScopedType> types, Envelope envelope) =>
        [.. types.Select(t => Resolve<T>(t.Type, envelope))];
}
