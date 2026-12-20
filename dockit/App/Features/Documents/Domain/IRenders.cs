namespace DocKit.Features.Documents.Domain;

public interface IRenders {
    string Render(string format, string template, object view);
}
