namespace Messages.Contracts;

public enum EnvelopeStage {
    Waiting,
    Validate,
    BeforeHooks,
    Handle,
    AfterHooks,
    Done,
}
