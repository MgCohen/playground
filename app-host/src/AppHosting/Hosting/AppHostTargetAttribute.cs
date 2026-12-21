namespace AppHosting;

// A host project declares its host with this attribute. The source generator finds it in the referenced
// assemblies, so a new host needs no change in the build files. The host type needs a constructor (string[] args).
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class AppHostTargetAttribute(string name, Type host) : Attribute {
    public string Name { get; } = name;
    public Type Host { get; } = host;
}
