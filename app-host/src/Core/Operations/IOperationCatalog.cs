namespace AppHosting;

// Optional, beside IOperationConverter: the description and the parameters of each operation.
public interface IOperationCatalog {
    IReadOnlyList<OperationInfo> Operations { get; }
}
