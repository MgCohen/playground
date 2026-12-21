namespace Messages.Handlers;

using TypeScan;

sealed class OrphanBehaviours(TypesOf types, IReadOnlyList<Pipeline> pipelines, IReadOnlyList<Type> known) {
    const string KeepDefault = "- To keep the default pipeline: remove services.WithoutDefaultPipeline().";

    static readonly Type[] DefaultBases = [typeof(Validator<>), typeof(BeforeHook<>), typeof(AfterHook<>)];

    internal IEnumerable<string> Hooks() =>
        [.. Found().Where(found => !IsAccepted(found)).Select(HookText)];

    internal static string HandlerText(Type handler, Type message) {
        var name = TypeText.Of(message);
        return $"{handler.FullName} is a handler of {name}, and no pipeline takes it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>()." + Environment.NewLine
            + KeepDefault;
    }

    IEnumerable<ServiceImplementation> Found() =>
        DefaultBases.Concat(pipelines.SelectMany(p => BasesOf(p.Definition))).Distinct()
            .SelectMany(types.Of)
            .Where(found => !found.Implementation.IsGenericTypeDefinition && types.Scope.InNamespaces(found.Implementation))
            .GroupBy(found => found.Implementation)
            .Select(group => group.First());

    static IEnumerable<Type> BasesOf(PipelineDefinition definition) => definition.ValidatorBases.Concat(definition.HookBases);

    bool IsAccepted(ServiceImplementation found) =>
        pipelines.Any(p => BasesOf(p.Definition).Any(b => Closed(found.Implementation, b) is { } closed
            && KindsOf(found.Implementation).Any(kind => p.Definition.Accepts(kind, found.Implementation) != Acceptance.Refuse)
            && Meets(closed.GetGenericArguments()[0], p.Message)));

    static Type? Closed(Type implementation, Type behaviourBase) =>
        ClosedBase.Of(implementation, behaviourBase) ?? ClosedBase.InterfaceOf(implementation, behaviourBase);

    static IEnumerable<Type> KindsOf(Type implementation) =>
        new[] { typeof(IValidation), typeof(IBeforeCall), typeof(IAfterCall) }.Where(kind => kind.IsAssignableFrom(implementation));

    static Type KindOf(Type implementation) =>
        typeof(IValidation).IsAssignableFrom(implementation) ? typeof(IValidation)
        : typeof(IBeforeCall).IsAssignableFrom(implementation) ? typeof(IBeforeCall)
        : typeof(IAfterCall);

    bool Meets(Type message, Type pipelineMessage) =>
        MessageTypes.Reaches(message, pipelineMessage)
        || MessageTypes.Reaches(pipelineMessage, message)
        || known.Any(m => MessageTypes.Reaches(m, message) && MessageTypes.Reaches(m, pipelineMessage));

    static string HookText(ServiceImplementation found) {
        var kind = KindOf(found.Implementation);
        var name = TypeText.Of(found.Service.GetGenericArguments()[0]);
        var text = $"{found.Implementation.FullName} is {KindText(kind)} of {name}, and no pipeline accepts it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>(), "
            + "and handle the message with a handler." + Environment.NewLine
            + $"- To run it in a pipeline that refuses it: make the Where or Filter of that pipeline accept {found.Implementation.Name}."
            + Environment.NewLine
            + $"- To run it in a pipeline of a wider type: make it {KindText(kind)} of that wider type." + Environment.NewLine;
        return text + KeepDefault;
    }

    static string KindText(Type kind) =>
        kind == typeof(IValidation) ? "a validator" : kind == typeof(IBeforeCall) ? "a before hook" : "an after hook";
}
