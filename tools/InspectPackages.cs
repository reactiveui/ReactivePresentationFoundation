using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

var feed = Path.GetFullPath("artifacts/packages");
var files = Directory.GetFiles(feed, "*.nupkg");
if (files.Length != 10) throw new InvalidDataException($"Expected ten packages; found {files.Length}.");
foreach (var file in files)
{
    using var archive = ZipFile.OpenRead(file);
    var nuspec = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
    using var specification = nuspec.Open();
    var xml = XDocument.Load(specification);
    var ns = xml.Root!.Name.Namespace;
    var id = xml.Root.Element(ns + "metadata")!.Element(ns + "id")!.Value;
    if (!id.StartsWith("RPF.", StringComparison.Ordinal)) throw new InvalidDataException($"Unexpected package: {id}");
    var native = archive.Entries.Count(entry => entry.FullName.Contains("/native/", StringComparison.Ordinal));
    if (id is "RPF.Native" or "RPF.Platform.Rust" && native != 6) throw new InvalidDataException($"{id} lacks six native RID assets.");
    foreach (var entry in archive.Entries.Where(entry => entry.FullName.StartsWith("lib/", StringComparison.Ordinal) && entry.FullName.EndsWith(".dll", StringComparison.Ordinal)))
    {
        using var stream = entry.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        using var pe = new PEReader(copy);
        var metadata = pe.GetMetadataReader();
        var assembly = metadata.GetString(metadata.GetAssemblyDefinition().Name);
        if (!assembly.StartsWith("RPF.", StringComparison.Ordinal) && assembly is not "PresentationCore" and not "PresentationFramework") throw new InvalidDataException($"Unexpected managed payload {assembly}.");
        Console.WriteLine($"{id}: {assembly}; native assets={native}");
    }

    if (id == "RPF.Sdk")
    {
        foreach (var expected in new[] { "Sdk/Sdk.props", "Sdk/Sdk.targets", "Sdk/WpfBootstrap.cs", "tools/net10.0/RPF.Xaml.Compiler.dll", "tools/net10.0/RPF.Xaml.Compiler.runtimeconfig.json" })
            if (archive.GetEntry(expected) is null) throw new InvalidDataException($"SDK payload missing {expected}.");
        if (archive.Entries.Any(entry => entry.FullName.StartsWith("lib/", StringComparison.Ordinal))) throw new InvalidDataException("SDK must delegate runtime dependencies to first-party packages.");
        Console.WriteLine($"{id}: SDK/compiler payload verified");
    }
}
