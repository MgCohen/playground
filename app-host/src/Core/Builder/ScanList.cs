namespace AppHosting;

using System.Reflection;

// The assemblies that the ScanTypes calls of the app add. The builder makes the type scan from them.
sealed class ScanList {
    public List<Assembly> Assemblies { get; } = [];
}
