using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    internal const string Runner = "ManipulationsProcessorsFocusedV495";
    internal static readonly string[] Actors = ["System.Windows.Input.Manipulations"];
    internal static readonly string[] Owners = [
        "src/RPF.Input.Manipulations/InertiaExpansionBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaParameters2D.cs",
        "src/RPF.Input.Manipulations/InertiaProcessor2D.cs",
        "src/RPF.Input.Manipulations/InertiaRotationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaTranslationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaValidation.cs",
        "src/RPF.Input.Manipulations/Lazy.cs",
        "src/RPF.Input.Manipulations/Manipulation2DCompletedEventArgs.cs",
        "src/RPF.Input.Manipulations/Manipulation2DDeltaEventArgs.cs",
        "src/RPF.Input.Manipulations/Manipulation2DStartedEventArgs.cs",
        "src/RPF.Input.Manipulations/ManipulationDelta2D.cs",
        "src/RPF.Input.Manipulations/ManipulationParameters2D.cs",
        "src/RPF.Input.Manipulations/ManipulationPivot2D.cs",
        "src/RPF.Input.Manipulations/ManipulationProcessor2D.cs",
        "src/RPF.Input.Manipulations/ManipulationProcessorValidation.cs",
        "src/RPF.Input.Manipulations/ManipulationSequence.cs",
        "src/RPF.Input.Manipulations/ManipulationVelocities2D.cs",
        "src/RPF.Input.Manipulations/Manipulations2DExtensions.cs",
        "src/RPF.Input.Manipulations/PointF.cs",
        "src/RPF.Input.Manipulations/VectorF.cs"];
    internal static readonly string[] NonExecutableOwners = [
        "src/RPF.Input.Manipulations/Manipulations2D.cs"];
    internal static readonly string[] ContextOwners = [
        "src/RPF.Input.Manipulations/Manipulator2D.cs"];
    internal static readonly string[] GeneratedDocuments = [
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/RPF.Input.Manipulations.GlobalUsings.g.cs",
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/.NETCoreApp,Version=v10.0.AssemblyAttributes.cs",
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/RPF.Input.Manipulations.AssemblyInfo.cs"];
    internal sealed record SourceDocument(string document, string source, string relative, string role, string sha256);

    internal static SourceDocument[] Sources(string actor, string product)
    {
        string dll = Path.Combine(actor, "System.Windows.Input.Manipulations.dll"), pdb = Path.Combine(actor, "System.Windows.Input.Manipulations.pdb");
        Pair(dll, pdb);
        using var pe = new PEReader(File.OpenRead(dll));
        var assemblyMetadata = pe.GetMetadataReader(); var definition = assemblyMetadata.GetAssemblyDefinition();
        Require(assemblyMetadata.GetString(definition.Name) == Actors[0] && definition.Version == new Version(10, 0, 0, 0)
            && Convert.ToHexStringLower(assemblyMetadata.GetBlobBytes(definition.PublicKey)) == "00000000000000000400000000000000", "Actual canonical Manipulations name/version/ECMA public key required.");
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = provider.GetMetadataReader();
        // Enum source may have no portable-PDB document because it has no executable methods.
        // Its actual whole-source hash is retained independently in the parent source inventory.
        ScopeMetadata.Verify(assemblyMetadata);
        foreach (string owner in NonExecutableOwners) Require(File.Exists(Path.Combine(product, owner)), "Complete zero-executable enum source required: " + owner);
        var known = Owners.Concat(ContextOwners).Concat(NonExecutableOwners).Concat(GeneratedDocuments).ToArray();
        var proofs = new List<SourceDocument>();
        foreach (var handle in metadata.Documents)
        {
            var document = metadata.GetDocument(handle); string name = metadata.GetString(document.Name);
            var matches = known.Where(owner => Matches(name, owner)).ToArray();
            Require(matches.Length == 1, "Every actual paired-PDB document must match one explicit new/context/generated source: " + name);
            string owner = matches[0], source = Path.GetFullPath(Path.Combine(product, owner));
            string checksum = Convert.ToHexStringLower(metadata.GetBlobBytes(document.Hash));
            Require(metadata.GetGuid(document.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Hash(source) == checksum, "Actual source/PDB SHA256 disagreement: " + owner);
            proofs.Add(new(name, source, owner, Owners.Contains(owner) ? "new-whole-owner" : ContextOwners.Contains(owner) ? "existing-context-owner" : NonExecutableOwners.Contains(owner) ? "new-zero-executable-enum-owner" : "generated-nonexecutable-document", checksum));
        }
        foreach (string owner in Owners.Concat(ContextOwners))
            Require(proofs.Count(p => p.relative == owner) == 1, "Exactly one actual source/PDB document required: " + owner);
        Require(proofs.Select(p => p.relative).Distinct(StringComparer.Ordinal).Count() == proofs.Count, "Duplicate actual PDB document mapping forbidden.");
        foreach (var handle in metadata.MethodDebugInformation)
        {
            var info = metadata.GetMethodDebugInformation(handle);
            foreach (var point in info.GetSequencePoints().Where(p => !p.IsHidden))
            {
                var document = point.Document.IsNil ? info.Document : point.Document;
                Require(!document.IsNil, "Every visible actual sequence point needs a paired source document.");
                string name = metadata.GetString(metadata.GetDocument(document).Name);
                Require(Owners.Concat(ContextOwners).Any(owner => Matches(name, owner)), "Visible executable method cannot be classified as generated/unknown context: " + name);
            }
        }
        return proofs.ToArray();
    }
    internal static bool Matches(string document, string owner) => document.Replace('\\', '/') == owner || (!Path.IsPathRooted(owner) && document.Replace('\\', '/').EndsWith("/" + owner, StringComparison.Ordinal));
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    internal static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
    internal static bool SameBytes(string left, string right)
    {
        using var a = File.OpenRead(left); using var b = File.OpenRead(right);
        if (a.Length != b.Length) return false;
        byte[] x = new byte[65536], y = new byte[65536];
        while (true) { int n = a.Read(x); if (n == 0) return b.ReadByte() == -1; b.ReadExactly(y.AsSpan(0, n)); if (!x.AsSpan(0, n).SequenceEqual(y.AsSpan(0, n))) return false; }
    }
    internal static string Mvid(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
    }
    internal static string? ManagedMvid(string path)
    {
        if (!Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        try { using var pe = new PEReader(File.OpenRead(path)); return pe.HasMetadata ? Mvid(path) : null; }
        catch (BadImageFormatException) { return null; }
    }
    internal static void Pair(string dll, string pdb)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var id = symbols.GetMetadataReader().DebugMetadataHeader!.Id;
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(entry);
        Require(cv.Age == 1 && cv.Guid == new Guid(id.AsSpan(0, 16)) && entry.Stamp == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(id.AsSpan(16, 4)), "Actual product DLL/PDB pairing mismatch.");
    }
    internal static bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    internal static Dictionary<string, string> Inventory(IEnumerable<string> roots) => roots.Where(Directory.Exists).SelectMany(r => Directory.GetFiles(r, "*", SearchOption.AllDirectories)).Select(Path.GetFullPath).Distinct().Order(StringComparer.Ordinal).ToDictionary(p => p, Hash);
    internal static bool Same(Dictionary<string, string> before, Dictionary<string, string> after) => before.Count == after.Count && before.All(p => after.TryGetValue(p.Key, out string? value) && p.Value == value);
    internal static void Save(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }
}
