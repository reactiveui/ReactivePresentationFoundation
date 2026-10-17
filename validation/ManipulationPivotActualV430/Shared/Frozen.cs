using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class Frozen
{
    internal const string Caller = "PivotReferenceCaller";
    internal const string CallerRelative = "capture/frozen-caller/PivotReferenceCaller.dll";
    internal const string HostRelative = "capture/frozen-host/CallerHost.dll";
    internal const string OfficialRelative = "capture/frozen-runtime/System.Windows.Input.Manipulations.dll";
    internal const string ReferenceRelative = "capture/closure/reference/System.Windows.Input.Manipulations.dll";
    // Root must inspect a fresh available genuine capture and pin these before replay.
    // No value is learned from an actual product execution.
    internal const string FileListHash = "e1312f7fe783106db581db20aae69c2b1164a4bc9802746020057a33c1efe146";
    internal const string OwnerListHash = "b604eb794cc7e7af6c3bdea747a600d5a3a6bdcc9cbe1ea5847ad391ae5a0487";
    internal const string ContextListHash = "0eb3fa931c3f8c1ebe8110d302350ca8167f1ac79229a6ac8775595310117d8d";
    internal const string NonExecutableListHash = "e34f64d2d04aa99ebdbd64ff13f122c3ad55b864c78ec6bb9d9cbabca90ab5a2";
    internal const string RawHash = "509825dc25e976d6f77414a3139001171ced21fce357ed9eb50b8a5cf916166d";
    internal const string RowsHash = "580c05bb7cbe2318c9802f9a5eb44817e38a139e301622e63c20704fa5a115d5";
    internal const string CallerHash = "e2bc0ea6d4cadec1b6f7461a1224bec554c4d75736b89f362bea39b2e2d884b7";
    internal const string OfficialHash = "f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7";
    internal const string ReferenceHash = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55";
    internal static readonly int RowCount = 1476;
    internal static readonly int ReturnCount = 1476;
    internal static readonly int ThrowCount = 0;

    internal static void Verify(string harness, string fixtures)
    {
        Guard.Require(FileListHash.Length == 64 && Guard.Hash(Path.Combine(fixtures, "SHA256SUMS")) == FileListHash, "Frozen full inventory pin pending or mismatched; root must freeze and pin original genuine closure.");
        Guard.Require(Guard.Hash(Path.Combine(harness, "records/product-source-owners.txt")) == OwnerListHash && File.ReadAllLines(Path.Combine(harness, "records/product-source-owners.txt")).SequenceEqual(Guard.Owners), "Pinned complete owner scope mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(harness, "records/product-context-owners.txt")) == ContextListHash && File.ReadAllLines(Path.Combine(harness, "records/product-context-owners.txt")).SequenceEqual(Guard.ContextOwners), "Pinned existing context scope mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(harness, "records/product-nonexecutable-owners.txt")) == NonExecutableListHash && File.ReadAllLines(Path.Combine(harness, "records/product-nonexecutable-owners.txt")).SequenceEqual(Guard.NonExecutableOwners), "Pinned complete zero-executable enum scope mismatch.");
        string[] inventory = File.ReadAllLines(Path.Combine(fixtures, "SHA256SUMS"));
        Guard.Require(inventory.All(l => l.Length > 66 && l[64..66] == "  "), "Invalid frozen SHA256 inventory.");
        string[] names = inventory.Select(l => l[66..]).ToArray();
        Guard.Require(names.Distinct(StringComparer.Ordinal).Count() == names.Length && names.Order(StringComparer.Ordinal).SequenceEqual(Directory.GetFiles(fixtures, "*", SearchOption.AllDirectories).Where(p => Path.GetRelativePath(fixtures, p) != "SHA256SUMS").Select(p => Path.GetRelativePath(fixtures, p).Replace('\\', '/')).Order(StringComparer.Ordinal)), "Frozen recursive inventory completeness mismatch.");
        foreach (string line in inventory)
        {
            string file = Path.GetFullPath(Path.Combine(fixtures, line[66..]));
            Guard.Require(Guard.Under(file, fixtures) && Guard.Hash(file) == line[..64], "Frozen closure changed: " + file);
        }
        VerifyOriginal(fixtures);
        VerifyPdbDocuments(fixtures);
    }

    internal static void VerifyOriginal(string fixtures)
    {
        string raw = Path.Combine(fixtures, "capture/genuine-full.raw.json"), rows = Path.Combine(fixtures, "derived/genuine-full.rows.json");
        Guard.Require(Guard.Hash(raw) == RawHash && Guard.Hash(rows) == RowsHash, "Pinned original genuine envelope/result bytes changed or pins pending.");
        Guard.Require(File.ReadAllBytes(raw).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(fixtures, "derived/genuine-full.envelope.json"))), "Original full envelope must remain byte for byte intact.");
        using var capture = JsonDocument.Parse(File.ReadAllText(raw)); var root = capture.RootElement;
        Guard.Require(root.GetProperty("origin").GetString() == "genuine" && root.GetProperty("method").GetString() == "Run" && root.GetProperty("availabilityEstablished").GetBoolean() && !root.GetProperty("unexpectedProductDependency").GetBoolean(), "Successful genuinely available Run capture required; preparation is insufficient.");
        Guard.Require(File.ReadAllText(Path.Combine(fixtures, "capture/genuine-full.exit.txt")).Trim() == "0" && File.ReadAllText(Path.Combine(fixtures, "capture/availability.exit.txt")).Trim() == "0", "Original availability/full capture exits must succeed.");
        using var availability = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "capture/availability.raw.json")));
        Guard.Require(availability.RootElement.GetProperty("origin").GetString() == "genuine" && availability.RootElement.GetProperty("method").GetString() == "Availability" && availability.RootElement.GetProperty("availabilityEstablished").GetBoolean(), "Original separate available genuine envelope required.");
        Guard.Require(!availability.RootElement.GetProperty("unexpectedProductDependency").GetBoolean()
            && availability.RootElement.GetProperty("actor").GetProperty("sha256").GetString() == OfficialHash
            && availability.RootElement.GetProperty("caller").GetProperty("sha256").GetString() == CallerHash
            && availability.RootElement.GetProperty("result").GetString() == root.GetProperty("availability").GetString(), "Original separate availability must match the full capture's original actor/caller and rows.");
        string caller = Path.Combine(fixtures, CallerRelative), official = Path.Combine(fixtures, OfficialRelative);
        Guard.Require(Guard.Hash(caller) == CallerHash && root.GetProperty("caller").GetProperty("sha256").GetString() == CallerHash && root.GetProperty("caller").GetProperty("mvid").GetString() == Guard.Mvid(caller), "Original frozen caller identity mismatch.");
        Guard.Require(Guard.Hash(official) == OfficialHash && root.GetProperty("actor").GetProperty("sha256").GetString() == OfficialHash && root.GetProperty("actor").GetProperty("mvid").GetString() == Guard.Mvid(official), "Original official actor identity mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(fixtures, ReferenceRelative)) == ReferenceHash, "Original official reference identity mismatch.");
        using (var pe = new PEReader(File.OpenRead(official)))
        {
            var metadata = pe.GetMetadataReader(); var definition = metadata.GetAssemblyDefinition();
            Guard.Require(metadata.GetString(definition.Name) == Guard.Actors[0] && definition.Version == new Version(10, 0, 0, 0) && Convert.ToHexStringLower(metadata.GetBlobBytes(definition.PublicKey)) == "00000000000000000400000000000000", "Original genuine canonical assembly identity required.");
        }
        Guard.Require(root.GetProperty("bindings").EnumerateArray().All(b => !b.GetProperty("name").GetString()!.StartsWith("RPF.", StringComparison.Ordinal)), "Genuine actor bindings cannot include product assemblies.");
        Guard.Require(File.ReadAllText(rows) == root.GetProperty("result").GetString(), "Frozen rows must be the pure original result string without normalization.");
        Guard.Require(Projection.Evaluate(rows, rows, Path.Combine(fixtures, "derived/ordered-ids.json")).pass, "Original pinned unique ordered corpus/count proof failed.");
    }

    internal static void VerifyPdbDocuments(string fixtures)
    {
        using var map = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "derived/pdb-documents.json")));
        foreach (string assembly in new[] { CallerRelative, HostRelative })
        {
            Guard.Pair(Path.Combine(fixtures, assembly), Path.ChangeExtension(Path.Combine(fixtures, assembly), ".pdb"));
            using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(Path.Combine(fixtures, assembly), ".pdb")));
            var pdb = symbols.GetMetadataReader();
            var entries = map.RootElement.EnumerateArray().Where(e => e.GetProperty("assembly").GetString() == assembly).ToArray();
            Guard.Require(entries.Length == pdb.Documents.Count, "Complete original PDB document list required: " + assembly);
            foreach (var handle in pdb.Documents)
            {
                var doc = pdb.GetDocument(handle); string name = pdb.GetString(doc.Name);
                var matches = entries.Where(e => e.GetProperty("document").GetString() == name).ToArray();
                Guard.Require(matches.Length == 1, "Unique frozen original PDB document required: " + name);
                string file = Path.GetFullPath(Path.Combine(fixtures, matches[0].GetProperty("file").GetString()!));
                Guard.Require(Guard.Under(file, fixtures) && pdb.GetGuid(doc.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Guard.Hash(file) == Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)), "Frozen original PDB document checksum mismatch: " + name);
            }
        }
    }
}
