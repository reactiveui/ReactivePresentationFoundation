using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("FreezePack ORIGINAL_CAPTURE FRESH_EXTERNAL_FROZEN PRODUCT_REPO");
string original = Path.GetFullPath(args[0]), frozen = Path.GetFullPath(args[1]), product = Path.GetFullPath(args[2]);
Guard.Require(Directory.Exists(original) && !Directory.Exists(frozen) && !File.Exists(frozen), "Existing genuine capture and fresh Frozen directory required.");
Guard.Require(!Guard.Under(frozen, product) && !Guard.Under(frozen, original) && !Guard.Under(original, frozen), "Frozen must be external to the repository and original capture.");
Guard.Require(Guard.Hash(Path.Combine(original, "genuine-full.raw.json")) == Frozen.RawHash, "Pinned original full envelope required before any copy.");
foreach (var path in Directory.EnumerateFileSystemEntries(original, "*", SearchOption.AllDirectories))
    Guard.Require((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0, "Original capture must have no symlink/reparse entries: " + path);
var before = Guard.Inventory([original]);
Directory.CreateDirectory(Path.Combine(frozen, "capture"));
Directory.CreateDirectory(Path.Combine(frozen, "derived"));
foreach (var file in before)
{
    string destination = Path.Combine(frozen, "capture", Path.GetRelativePath(original, file.Key));
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(file.Key, destination, false);
    Guard.Require(Guard.Hash(destination) == file.Value && File.ReadAllBytes(file.Key).AsSpan().SequenceEqual(File.ReadAllBytes(destination)), "Original capture byte-copy mismatch: " + file.Key);
}
string raw = Path.Combine(frozen, "capture/genuine-full.raw.json");
File.Copy(raw, Path.Combine(frozen, "derived/genuine-full.envelope.json"));
using (var document = JsonDocument.Parse(File.ReadAllText(raw)))
{
    string result = document.RootElement.GetProperty("result").GetString()!;
    File.WriteAllText(Path.Combine(frozen, "derived/genuine-full.rows.json"), result, new UTF8Encoding(false));
    using var rows = JsonDocument.Parse(result);
    Guard.Save(Path.Combine(frozen, "derived/ordered-ids.json"), rows.RootElement.EnumerateArray().Select(row => row.GetProperty("id").GetString()).ToArray());
}
var docs = new List<object>();
var originalSources = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (string assembly in new[] { Frozen.CallerRelative, Frozen.HostRelative })
{
    string dll = Path.Combine(frozen, assembly);
    Guard.Pair(dll, Path.ChangeExtension(dll, ".pdb"));
    using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(dll, ".pdb")));
    var pdb = symbols.GetMetadataReader(); int index = 0;
    foreach (var handle in pdb.Documents)
    {
        var doc = pdb.GetDocument(handle); string name = pdb.GetString(doc.Name);
        // The original PDB names the original build source, including generated obj documents.
        // No source compilation or generated-source regeneration is permitted.
        string source = Path.GetFullPath(name);
        Guard.Require(Path.IsPathFullyQualified(name) && File.Exists(source), "Original caller/host PDB document missing; do not regenerate: " + name);
        string expected = Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash));
        Guard.Require(pdb.GetGuid(doc.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Guard.Hash(source) == expected, "Original PDB document checksum mismatch: " + name);
        Guard.Require(!originalSources.TryGetValue(source, out string? seen) || seen == expected, "Conflicting original PDB document checksum: " + name);
        originalSources[source] = expected;
        string relative = "pdb-documents/" + Path.GetFileNameWithoutExtension(assembly) + "/" + (index++).ToString("D4", System.Globalization.CultureInfo.InvariantCulture) + "/" + Path.GetFileName(name);
        string target = Path.Combine(frozen, relative); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(source, target, false);
        Guard.Require(Guard.Hash(source) == expected && Guard.Hash(target) == expected && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(target)), "PDB document changed during freeze: " + name);
        docs.Add(new { assembly, document = name, file = relative, sha256 = expected });
    }
}
Guard.Save(Path.Combine(frozen, "derived/pdb-documents.json"), docs);
Guard.Save(Path.Combine(frozen, "derived/original-pdb-source-inventory.json"), originalSources);
Guard.Save(Path.Combine(frozen, "derived/original-capture-inventory.json"), before.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => Path.GetRelativePath(original, p.Key).Replace('\\', '/'), p => p.Value));
Frozen.VerifyOriginal(frozen);
Frozen.VerifyPdbDocuments(frozen);
Guard.Require(Guard.Same(before, Guard.Inventory([original])), "Original capture changed during freeze.");
File.WriteAllText(Path.Combine(frozen, "PROVENANCE.md"), "# Manipulation pivot cohort V430 root freeze\n\nComplete original V413 genuine capture copied byte for byte under capture/. The unchanged public-only caller was compiled against official references and captured with the separately identified genuine Manipulations runtime PE. The complete original envelope and pure original result string are independently pinned; no actual-derived expectations. Every original caller/host PDB document is copied by its original SHA256 without rebuilding. Source capture recursive inventory was checked before and after.\n", new UTF8Encoding(false));
string manifest = Path.Combine(frozen, "SHA256SUMS");
string[] inventory = Directory.GetFiles(frozen, "*", SearchOption.AllDirectories).Select(p => (file: p, relative: Path.GetRelativePath(frozen, p).Replace('\\', '/'))).OrderBy(p => p.relative, StringComparer.Ordinal).Select(p => Guard.Hash(p.file) + "  " + p.relative).ToArray();
File.WriteAllText(manifest, string.Join("\n", inventory) + "\n", new UTF8Encoding(false));
Guard.Require(Guard.Same(before, Guard.Inventory([original])), "Original capture changed before completed manifest.");
Guard.Require(originalSources.All(p => Guard.Hash(p.Key) == p.Value), "Original caller/host whole PDB sources changed before completed manifest.");
Console.WriteLine("FREEZE COMPLETE; root must review and pin Shared/Frozen.cs FileListHash before any replay acceptance: " + Guard.Hash(manifest));
Console.WriteLine("Original pinned raw and pure result: " + Frozen.RawHash + " " + Frozen.RowsHash);
