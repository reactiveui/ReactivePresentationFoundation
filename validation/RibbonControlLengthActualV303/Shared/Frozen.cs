using System.Reflection.Metadata;
using System.Text.Json;
using System.Text.Json.Nodes;
internal static class Frozen
{
    internal const string Caller = "RibbonControlLengthReferenceCaller";
    internal const string CallerRelative = "capture/frozen-caller/RibbonControlLengthReferenceCaller.dll";
    internal const string HostRelative = "capture/frozen-host/CallerHost.dll";
    internal const string OfficialRelative = "capture/closure/runtime-ribbon-from-package.dll";
    internal const string EnumOwner = "src/RPF.Ribbon/RibbonControlLengthUnitType.cs";
    internal static readonly string[] Actors = ["System.Windows.Controls.Ribbon", "PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml", "System.Windows.Extensions"];
    // Root runs FreezePack exactly once against the original capture, then pins the printed SHA here.
    // PENDING deliberately prevents replay acceptance until the fresh full closure has been reviewed.
    internal const string FileListHash = "3f96a5eff1f5b0e86657d8944c6aeff1d95fd0fdd746aa941e8f98d1d2168d57";
    internal const string OwnerListHash = "a3f23f5b3e65646a763d77e606f9c44ce1786c5081b1561ac03257df4f40b62f";
    internal const string RawHash = "8b0819ec9c4fd08604a10285ec7cfd15e5670b952dfdfa06f3d96c7e660fd192";
    internal const string RowsHash = "0e2a013fd60bef4dac70e19e467df138ac80b62389cc31314894fd06e57f62bf";
    internal const string CallerHash = "8346c09c6f6cee559587801bc4a10f620f74ce3c2cb5c70be9cadf64308eb5de";
    internal const string OfficialHash = "892f63a39fbc2894bb92458b8541d96e0f53813991684b11d51263bfc60088fa";
    internal const string ReferenceHash = "42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448";
    internal static void Verify(string harness, string fixtures)
    {
        Guard.Require(FileListHash.Length == 64 && Guard.Hash(Path.Combine(fixtures, "SHA256SUMS")) == FileListHash, "Frozen inventory pin pending or mismatched; root must first freeze and pin the complete original closure.");
        Guard.Require(Guard.Hash(Path.Combine(harness, "records/product-source-owners.txt")) == OwnerListHash, "Owner scope mismatch.");
        string[] inventory = File.ReadAllLines(Path.Combine(fixtures, "SHA256SUMS"));
        Guard.Require(inventory.All(l => l.Length > 66 && l[64..66] == "  "), "Invalid frozen SHA256 inventory.");
        string[] names = inventory.Select(l => l[66..]).ToArray();
        Guard.Require(names.Distinct(StringComparer.Ordinal).Count() == names.Length && names.Order(StringComparer.Ordinal).SequenceEqual(Directory.GetFiles(fixtures, "*", SearchOption.AllDirectories).Where(p => Path.GetRelativePath(fixtures, p) != "SHA256SUMS").Select(p => Path.GetRelativePath(fixtures, p).Replace('\\', '/')).Order(StringComparer.Ordinal)), "Frozen inventory completeness mismatch.");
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
        Guard.Require(Guard.Hash(raw) == RawHash && Guard.Hash(rows) == RowsHash, "Pinned original envelope/result bytes changed.");
        Guard.Require(File.ReadAllBytes(raw).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(fixtures, "derived/genuine-full.envelope.json"))), "Original full raw envelope must be preserved byte for byte.");
        using var capture = JsonDocument.Parse(File.ReadAllText(raw)); var root = capture.RootElement;
        Guard.Require(root.GetProperty("origin").GetString() == "genuine" && root.GetProperty("method").GetString() == "Run" && root.GetProperty("availabilityEstablished").GetBoolean() && !root.GetProperty("unexpectedProductDependency").GetBoolean(), "Available genuine Run capture required.");
        Guard.Require(Guard.Hash(Path.Combine(fixtures, CallerRelative)) == CallerHash && root.GetProperty("caller").GetProperty("sha256").GetString() == CallerHash, "Original caller identity mismatch.");
        string official = Path.Combine(fixtures, OfficialRelative);
        Guard.Require(Guard.Hash(official) == OfficialHash && root.GetProperty("actor").GetProperty("sha256").GetString() == OfficialHash && root.GetProperty("actor").GetProperty("mvid").GetString() == Guard.Mvid(official), "Original official actor identity mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(fixtures, "capture/closure/reference/System.Windows.Controls.Ribbon.dll")) == ReferenceHash, "Original 10.0.13 reference identity mismatch.");
        Guard.Require(File.ReadAllText(rows) == root.GetProperty("result").GetString(), "Frozen rows must be the pure original result string, with no normalization.");
        Guard.Require(Projection.Evaluate(rows, rows, Path.Combine(fixtures, "derived/ordered-ids.json")).pass, "Original 8682/7271/1411 unique ordered-ID corpus proof failed.");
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
                Guard.Require(Guard.Under(file, fixtures) && pdb.GetGuid(doc.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Guard.Hash(file) == Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)), "Frozen original PDB source checksum mismatch: " + name);
            }
        }
    }
    internal static void Sources(string actor, string product)
    {
        Guard.Pair(Path.Combine(actor, "System.Windows.Controls.Ribbon.dll"), Path.Combine(actor, "System.Windows.Controls.Ribbon.pdb"));
        using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.Combine(actor, "System.Windows.Controls.Ribbon.pdb")));
        var pdb = symbols.GetMetadataReader();
        foreach (string file in new[] { "RibbonControlLength.cs", "RibbonControlLengthConverter.cs", "RibbonControlLengthUnitType.cs" })
        {
            var docs = pdb.Documents.Select(h => pdb.GetDocument(h)).Where(d => Path.GetFileName(pdb.GetString(d.Name).Replace('\\', '/')) == file).ToArray();
            if (file == "RibbonControlLengthUnitType.cs")
            {
                Guard.Require(docs.Length <= 1, "At most one enum source document expected; zero-method PE/PDB proof belongs to coverage gate.");
                if (docs.Length == 0) continue;
            }
            else Guard.Require(docs.Length == 1, "Exactly one actual source document required: " + file);
            var doc = docs[0];
            Guard.Require(pdb.GetGuid(doc.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)) == Guard.Hash(Path.Combine(product, "src/RPF.Ribbon", file)), "Actual source checksum mismatch: " + file);
        }
    }
}
