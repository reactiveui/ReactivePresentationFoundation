using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

if (args.Length == 0)
{
    throw new ArgumentException("Supply one or more assemblies.");
}

foreach (var path in args)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var names = reader.TypeDefinitions
        .Select(handle => reader.GetTypeDefinition(handle))
        .Select(type => $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}")
        .Where(name => name is "System.Windows.GiveFeedbackEventArgs" or "System.Windows.GiveFeedbackEventHandler")
        .OrderBy(name => name, StringComparer.Ordinal)
        .ToArray();

    Console.WriteLine($"{Path.GetFileName(path)}\t{string.Join('\t', names)}");
    if (names.Length != 2)
    {
        throw new InvalidOperationException($"{path} contains {names.Length} selected type definitions.");
    }
}
