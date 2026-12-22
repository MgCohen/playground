namespace Messages.Handlers;

using Messages.Contracts;

public sealed class PipelineBuilder<TMessage>() : PipelineBuilder(typeof(TMessage)) where TMessage : class;

public class PipelineBuilder {
    readonly Type message;
    readonly List<PipelineFilter> filters = [];
    readonly List<Type> handlers = [];
    Type runner = typeof(InlineRunner);
    bool acrossScopes;
    int priority;
    TriggerScope? triggerScope;
    ThrowStop? throwStop;
    bool fromOriginal;

    public PipelineBuilder(Type message) {
        this.message = message ?? throw new ArgumentNullException(nameof(message));
    }

    public PipelineBuilder AcrossScopes() {
        acrossScopes = true;
        return this;
    }

    public PipelineBuilder Scope(TriggerScope triggerScope) {
        this.triggerScope = triggerScope;
        return this;
    }

    public PipelineBuilder StopOnThrow(ThrowStop throwStop) {
        this.throwStop = throwStop;
        return this;
    }

    public PipelineBuilder FromOriginal() {
        fromOriginal = true;
        return this;
    }

    public PipelineBuilder SetPriority(int priority) {
        this.priority = priority;
        return this;
    }

    public PipelineBuilder Where<TKind, TBase>() where TKind : class where TBase : class =>
        Where<TKind>(typeof(TBase));

    public PipelineBuilder Where<TKind>(Type type) where TKind : class {
        var kind = PipelineFilter.CheckKind(typeof(TKind));
        var filter = new PipelineFilter(kind, PipelineFilter.CheckBase(kind, type ?? throw new ArgumentNullException(nameof(type))), null);
        if (!filters.Contains(filter)) {
            filters.Add(filter);
        }
        return this;
    }

    public PipelineBuilder Filter<TKind>(Func<Type, bool> test) where TKind : class {
        filters.Add(new PipelineFilter(
            PipelineFilter.CheckKind(typeof(TKind)), null, test ?? throw new ArgumentNullException(nameof(test))));
        return this;
    }

    public PipelineBuilder Handlers(params Type[] handlers) {
        foreach (var handler in handlers ?? throw new ArgumentNullException(nameof(handlers))) {
            MessageTypes.OfHandler(handler);
            this.handlers.Add(handler);
        }
        return this;
    }

    public PipelineBuilder Runner<TRunner>() where TRunner : IRunner {
        runner = typeof(TRunner);
        return this;
    }

    public Pipeline Build(IServiceProvider services) =>
        Pipeline.Standalone(Definition(), services ?? throw new ArgumentNullException(nameof(services)));

    internal PipelineDefinition Definition() {
        List<Type> validatorBases = [.. filters
            .Where(f => f.Kind == typeof(IValidation) && f.Base is { IsGenericTypeDefinition: true })
            .Select(f => f.Base!)];
        return new(message, [.. filters], [.. handlers], [typeof(BeforeHook<>), typeof(AfterHook<>)],
            validatorBases.Count > 0 ? validatorBases : [typeof(Validator<>)], runner) {
            AcrossScopes = acrossScopes,
            Priority = priority,
            TriggerScope = triggerScope,
            ThrowStop = throwStop,
            FromOriginal = fromOriginal,
        };
    }
}
