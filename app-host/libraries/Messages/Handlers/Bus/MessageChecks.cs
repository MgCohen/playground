namespace Messages.Handlers;

// The levels of the message checks at the first publish. Register an instance as a service to change them.
public sealed record MessageChecks {
    public MessageCheckLevel NoHandler { get; init; } = MessageCheckLevel.Warning;
    public MessageCheckLevel OnlyDefault { get; init; } = MessageCheckLevel.Info;
}
