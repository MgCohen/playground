namespace Messages.Contracts;

public interface IBehaviour {
    TriggerScope? Scope { get; }

    int Priority { get; }
}
