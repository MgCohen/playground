namespace AppHosting;

// The pipeline stages: before (can replace the message), validation (can reject it), after (sees the result).
// Register each stage as a service of its interface. The bus runs them in the order of registration.
public interface IBeforeCall {
    ValueTask BeforeAsync(Envelope envelope);
}
