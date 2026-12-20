namespace DocKit.Features.Documents.Domain;

public sealed record SaveResult(List<string> Saved, Dictionary<string, List<string>> Errors) {
    public void Add(string key, List<string> errors) {
        if (errors.Count == 0) {
            Saved.Add(key);
        } else {
            Errors[key] = errors;
        }
    }
}
