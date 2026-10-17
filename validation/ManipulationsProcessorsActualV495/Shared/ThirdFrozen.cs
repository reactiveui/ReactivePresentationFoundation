using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class ThirdFrozen
{
    internal const string Caller = "ManipulationsSequenceSupplementCallerV557";
    internal const string CallerRelative = "supplement/capture/frozen-caller/ManipulationsSequenceSupplementCallerV557.dll";
    internal const string HostRelative = "supplement/capture/frozen-host/CallerHost.dll";
    internal const string OfficialRelative = "supplement/capture/frozen-runtime/System.Windows.Input.Manipulations.dll";
    internal const string ReferenceRelative = "supplement/capture/closure/reference/System.Windows.Input.Manipulations.dll";
    // Root must inspect a fresh available genuine capture and pin these before replay.
    // No value is learned from an actual product execution.
    internal const string RawHash = "3edddf4903166afe513119e7de28bb255e1dd034c9140c94c5201a4602a01889";
    internal const string RowsHash = "97f044b40cd5885c6b6947be7fcbbf5734d47d61a755dc0ec9aa4d0eecc554ce";
    internal const string CallerHash = "2e83ca1e76eb07ae2cbf8cd9b9282a09a5e59e4f35f3e4c9eea3b62c2fa2fe0b";
    internal const string OfficialHash = "f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7";
    internal const string ReferenceHash = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55";
    internal const long ExpandedLength = 6689829L;
    internal static readonly int RowCount = 80;
    internal static readonly int ReturnCount = 80;
    internal static readonly int ThrowCount = 0;

    internal static void VerifyOriginal(string fixtures)
    {
        string raw = Path.Combine(fixtures, "supplement/capture/genuine-full.raw.json"), rows = Path.Combine(fixtures, "supplement/derived/genuine-full.rows.json");
        Guard.Require(Guard.Hash(raw) == RawHash && Guard.Hash(rows) == RowsHash, "Pinned original genuine envelope/result bytes changed or pins pending.");
        Guard.Require(Guard.SameBytes(raw, Path.Combine(fixtures, "supplement/derived/genuine-full.envelope.json")), "Original full envelope must remain byte for byte intact.");
        using var capture = JsonDocument.Parse(File.ReadAllText(raw)); var root = capture.RootElement;
        Guard.Require(root.GetProperty("origin").GetString() == "genuine" && root.GetProperty("method").GetString() == "Run" && root.GetProperty("availabilityEstablished").GetBoolean() && !root.GetProperty("unexpectedProductDependency").GetBoolean(), "Successful genuinely available Run capture required; preparation is insufficient.");
        Guard.Require(File.ReadAllText(Path.Combine(fixtures, "supplement/capture/genuine-full.exit.txt")).Trim() == "0" && File.ReadAllText(Path.Combine(fixtures, "supplement/capture/availability.exit.txt")).Trim() == "0", "Original availability/full capture exits must succeed.");
        foreach (string exit in new[] { "guards.exit.txt", "full-guards.exit.txt", "full-original.exit.txt" })
            Guard.Require(File.ReadAllText(Path.Combine(fixtures, "supplement/capture/" + exit)).Trim() == "0", "All original availability/full guard and original-capture checks must succeed: " + exit);
        using var availability = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "supplement/capture/availability.raw.json")));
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
        Guard.Require(new FileInfo(rows).Length == ExpandedLength, "Exact independent original expanded byte length required.");
        Guard.Require(OriginalRowProof.Verify(rows, Path.Combine(fixtures, "supplement/derived/ordered-ids.json"), RowCount, ReturnCount, ThrowCount, inertia: false), "Original pinned unique ordered corpus/count proof failed.");
    }

    internal static void VerifyPdbDocuments(string fixtures)
    {
        using var map = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "supplement/derived/pdb-documents.json")));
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
