using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;

namespace OperationPatterns;

internal static class FrameworkTypes
{
    static readonly Lazy<HashSet<string>> Names = new(Load);

    public static bool Has(string space, string metadataName) => Names.Value.Contains(space + "." + metadataName);

    static HashSet<string> Load()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"))
        {
            try
            {
                using var stream = File.OpenRead(file);
                using var image = new PEReader(stream);
                if (!image.HasMetadata)
                {
                    continue;
                }
                var reader = image.GetMetadataReader();
                foreach (var handle in reader.TypeDefinitions)
                {
                    var type = reader.GetTypeDefinition(handle);
                    if ((type.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public)
                    {
                        names.Add(reader.GetString(type.Namespace) + "." + reader.GetString(type.Name));
                    }
                }
                foreach (var handle in reader.ExportedTypes)
                {
                    var type = reader.GetExportedType(handle);
                    names.Add(reader.GetString(type.Namespace) + "." + reader.GetString(type.Name));
                }
            }
            catch (BadImageFormatException)
            {
            }
        }
        return names;
    }
}
