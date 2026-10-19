using System.Security.Cryptography;
using Mono.Cecil;

if (args.Length != 2)
{
    return 2;
}

var assemblyPath = Path.GetFullPath(args[0]);
var assemblyDirectory = Path.GetDirectoryName(assemblyPath)!;
using var assembly = AssemblyDefinition.ReadAssembly(
    assemblyPath,
    new ReaderParameters { ReadingMode = ReadingMode.Immediate, InMemory = true });
var resources = new List<Resource>(assembly.MainModule.Resources);
resources.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
var satellites = Directory
    .EnumerateFiles(assemblyDirectory, "PresentationCore.resources.dll", SearchOption.AllDirectories)
    .OrderBy(path => Path.GetRelativePath(assemblyDirectory, path), StringComparer.Ordinal)
    .ToArray();
using var writer = new StreamWriter(new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None));
writer.WriteLine($"MANIFEST_RESOURCE_COUNT {resources.Count}");
foreach (var resource in resources)
{
    if (resource is EmbeddedResource embedded)
    {
        using var stream = embedded.GetResourceStream();
        var hash = SHA256.HashData(stream);
        writer.WriteLine($"MANIFEST {resource.Name}\t{resource.ResourceType}\t{(int)resource.Attributes}\t{stream.Length}\t{Convert.ToHexString(hash)}");
    }
    else
    {
        writer.WriteLine($"MANIFEST {resource.Name}\t{resource.ResourceType}\t{(int)resource.Attributes}\tN/A\tN/A");
    }
}

writer.WriteLine($"SATELLITE_COUNT {satellites.Length}");
foreach (var satellite in satellites)
{
    var relative = Path.GetRelativePath(assemblyDirectory, satellite).Replace(Path.DirectorySeparatorChar, '/');
    var hash = SHA256.HashData(File.ReadAllBytes(satellite));
    writer.WriteLine($"SATELLITE {relative}\t{new FileInfo(satellite).Length}\t{Convert.ToHexString(hash)}");
}

return 0;
