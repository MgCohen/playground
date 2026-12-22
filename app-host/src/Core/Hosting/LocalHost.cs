namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// A host with no transport, for code that holds the app (a Unity shell, a test): it sends with app.SendAsync.
// It is in the core, so it is never a deploy host.
public sealed class LocalHost : AppHost {
    protected override void Configure(string[] args) {
    }
}
