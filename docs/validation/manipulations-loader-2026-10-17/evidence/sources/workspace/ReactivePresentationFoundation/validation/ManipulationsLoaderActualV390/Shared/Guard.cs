using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    public static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    public static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    public static string TextHash(string text) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
    public static string Mvid(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
    }

    // Metadata only: the task compiled against the SDK's reference assemblies,
    // while the runner needs a genuine runtime closure for its own framework.
    public static object[] RuntimeClosure(string task, string runner, string genuineRuntime, IEnumerable<string> names)
    {
        var paths = names.Select(name => Path.Combine(runner, name + ".dll")).ToArray();
        var identities = paths.ToDictionary(path => Path.GetFileNameWithoutExtension(path), System.Reflection.AssemblyName.GetAssemblyName, StringComparer.Ordinal);
        var rows = new List<object>();
        foreach (var path in paths.Prepend(task))
        {
            if (path != task) Require(Hash(path) == Hash(Path.Combine(genuineRuntime, Path.GetFileName(path))), "Genuine MSBuild runtime bytes differ: " + path);
            using var pe = new PEReader(File.OpenRead(path));
            var metadata = pe.GetMetadataReader();
            var references = metadata.AssemblyReferences.Select(handle => metadata.GetAssemblyReference(handle)).Select(reference => new
            {
                name = metadata.GetString(reference.Name),
                version = reference.Version,
                token = Convert.ToHexString(metadata.GetBlobBytes(reference.PublicKeyOrToken)),
            }).ToArray();
            foreach (var reference in references)
            {
                if (reference.name == "System.Runtime") Require(reference.version.Major <= 10, "A net11 runtime dependency entered the net10 harness: " + path);
                if (!identities.TryGetValue(reference.name, out var actual)) continue;
                Require(actual.Version == reference.version && Convert.ToHexString(actual.GetPublicKeyToken() ?? []) == reference.token, "Task/MSBuild runtime reference identity differs: " + path + " -> " + reference.name);
            }
            rows.Add(new { path, identity = System.Reflection.AssemblyName.GetAssemblyName(path).FullName, sha256 = Hash(path), references });
        }
        return rows.ToArray();
    }

    public static Dictionary<string, string> Inventory(IEnumerable<string> roots) => roots
        .SelectMany(root => Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        .Select(Path.GetFullPath).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
        .ToDictionary(path => path, Hash, StringComparer.Ordinal);

    public static bool Same(Dictionary<string, string> before, Dictionary<string, string> after) =>
        before.Count == after.Count && before.All(row => after.TryGetValue(row.Key, out var value) && row.Value == value);

    public static bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    public static void Save(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(file, value, new JsonSerializerOptions { WriteIndented = true });
    }

    public static void PairSources(string dll, string pdb, string repository, IEnumerable<string> relativeSources)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = provider.GetMetadataReader();
        var id = metadata.DebugMetadataHeader!.Id;
        var codeView = pe.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
        Require(codeView.Age == 1 && codeView.Guid == new Guid(id.AsSpan(0, 16)), "Actual actor DLL/portable-PDB pairing failed: " + dll);
        foreach (string relative in relativeSources)
        {
            var matches = metadata.Documents.Select(handle => metadata.GetDocument(handle)).Where(document => metadata.GetString(document.Name).Replace('\\', '/').EndsWith("/" + relative, StringComparison.Ordinal)).ToArray();
            Require(matches.Length == 1, "Actual actor PDB lacks unique current source document: " + relative);
            var document = matches[0];
            Require(metadata.GetGuid(document.HashAlgorithm).ToString() == "8829d00f-11b8-4213-878b-770e8597ac16" && Convert.ToHexString(metadata.GetBlobBytes(document.Hash)) == Hash(Path.Combine(repository, relative)), "Actual actor PDB/current source SHA256 differs: " + relative);
        }
    }

    public static void Fixture(string directory)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "manifest.json")));
        var files = manifest.RootElement.GetProperty("files");
        Require(Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length == files.EnumerateObject().Count() + 1, "Fixture recursive file count changed.");
        foreach (var row in files.EnumerateObject()) Require(Hash(Path.Combine(directory, row.Name)) == row.Value.GetString(), "Frozen fixture changed: " + row.Name);
        foreach (var row in manifest.RootElement.GetProperty("originals").EnumerateObject()) Require(Hash(row.Name) == row.Value.GetString(), "Original input changed: " + row.Name);
        foreach (var tfm in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
        {
            string expected = tfm == "net8.0" ? "234216D125B119D4B83C8FEDF76B9B766C74FC4F185BEEB0A7DE1D49DC54ACCE" :
                tfm == "net9.0" ? "17AFA41D3FDE99F68302FCA083D26F37C072892A93F885A5165C912A27C5DCCE" :
                "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9";
            Require(Hash(Path.Combine(directory, "genuine", tfm, "System.Windows.Extensions.dll")) == expected, "Reviewed full genuine DLL hash required: " + tfm);
        }
    }
}
