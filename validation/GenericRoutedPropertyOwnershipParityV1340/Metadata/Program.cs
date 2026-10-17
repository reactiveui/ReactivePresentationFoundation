using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

if (args.Length == 2 && args[0] == "ownership")
{
    using var stream = File.OpenRead(args[1]);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    bool Wanted(string name) => name is "RoutedPropertyChangedEventArgs`1" or "RoutedPropertyChangedEventHandler`1";
    var definitions = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(t => Wanted(reader.GetString(t.Name))).Select(t => reader.GetString(t.Namespace) + "." + reader.GetString(t.Name)).ToArray();
    var forwards = reader.ExportedTypes.Select(reader.GetExportedType).Where(t => Wanted(reader.GetString(t.Name))).Select(t => new
    {
        name = reader.GetString(t.Namespace) + "." + reader.GetString(t.Name),
        t.IsForwarder,
        destination = t.Implementation.Kind == HandleKind.AssemblyReference ? reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)t.Implementation).Name) : t.Implementation.Kind.ToString(),
        version = t.Implementation.Kind == HandleKind.AssemblyReference ? reader.GetAssemblyReference((AssemblyReferenceHandle)t.Implementation).Version.ToString() : ""
    }).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new { definitions, forwards }));
    var owner = reader.GetString(reader.GetAssemblyDefinition().Name);
    var invalidFrameworkOwnership = owner == "PresentationFramework"
        && (definitions.Length != 2 || forwards.Length != 0);
    var invalidCoreOwnership = owner == "PresentationCore"
        && (definitions.Length != 0 || forwards.Length != 2
            || forwards.Any(f => !f.IsForwarder || f.destination != "PresentationFramework"));
    if (invalidFrameworkOwnership || invalidCoreOwnership) Environment.ExitCode = 1;
}
else FullMetadata.Run(args);
