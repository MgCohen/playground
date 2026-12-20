namespace DocKit.Plugins.Store.Domain;

public interface IRenders {
    string Render(string format, string template, object view);
}
