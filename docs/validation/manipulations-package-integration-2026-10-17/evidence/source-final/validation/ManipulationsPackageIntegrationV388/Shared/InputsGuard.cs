using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

public sealed record Actor(string Path, string Pdb, string Source, string Sha256, string PdbSha256, string Mvid);
public sealed record FrozenInputs(string Repository, string Feed, string Fixture, string Version, Actor[] Actors, Dictionary<string, string> Files);

internal static class InputsGuard
{
    public static readonly string[] Ids = ["RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.Ribbon", "RPF.Input.Manipulations", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Linux.DBus", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Browser.Servo", "RPF.Sdk"];
    public static readonly string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    public static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    public static string Mvid(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
    }
    public static void Pair(Actor actor, string repository)
    {
        using var stream = File.OpenRead(actor.Path);
        using var pe = new PEReader(stream);
        using var pdbStream = File.OpenRead(actor.Pdb);
        using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
        var metadata = provider.GetMetadataReader();
        var debug = pe.ReadDebugDirectory().Single(entry => entry.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(debug);
        var id = metadata.DebugMetadataHeader!.Id;
        Require(cv.Age == 1 && cv.Guid == new Guid(id.AsSpan(0, 16)) && debug.Stamp == BitConverter.ToUInt32(id.AsSpan(16, 4)), "PE/portable PDB identity differs: " + actor.Path);
        var documents = metadata.Documents.Select(metadata.GetDocument).Where(document => metadata.GetString(document.Name).Replace('\\', '/').EndsWith("/" + actor.Source, StringComparison.Ordinal)).ToArray();
        Require(documents.Length == 1, "Unique actor source document required: " + actor.Source);
        var document = documents.Single();
        Require(metadata.GetGuid(document.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Convert.ToHexString(metadata.GetBlobBytes(document.Hash)) == Hash(Path.Combine(repository, actor.Source)), "Actor PDB/current source SHA256 differs: " + actor.Source);
    }
    public static FrozenInputs Read(string path) => JsonSerializer.Deserialize<FrozenInputs>(File.ReadAllText(path)) ?? throw new InvalidDataException("Missing frozen inputs.");
    public static void Save(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(file, value, new JsonSerializerOptions { WriteIndented = true });
    }
    // Collection deliberately never hashes actor DLLs. Static collector instrumentation may modify them on disk.
    public static void DuringCollection(FrozenInputs inputs)
    {
        foreach (var root in new[] { inputs.Feed, inputs.Fixture })
        {
            var expected = inputs.Files.Keys.Where(path => path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
            Require(expected.SetEquals(Directory.GetFiles(root, "*", SearchOption.AllDirectories)), "Frozen feed/fixture file set changed: " + root);
        }
        foreach (var file in inputs.Files) Require(Hash(file.Key) == file.Value, "Frozen source/feed/fixture changed: " + file.Key);
    }
    // Run exclusively before collection begins and after its process has exited.
    public static void OutsideCollection(FrozenInputs inputs)
    {
        DuringCollection(inputs);
        foreach (var actor in inputs.Actors)
        {
            Require(Hash(actor.Path) == actor.Sha256 && Hash(actor.Pdb) == actor.PdbSha256 && Mvid(actor.Path) == actor.Mvid, "Actual actor SHA256/MVID changed: " + actor.Path);
            Pair(actor, inputs.Repository);
        }
    }
}
