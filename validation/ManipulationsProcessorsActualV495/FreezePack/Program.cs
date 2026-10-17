using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;
if (args.Length != 5) throw new ArgumentException("FreezePack ORIGINAL_INERTIA_CAPTURE ORIGINAL_MANIPULATION_CAPTURE ORIGINAL_SUPPLEMENT_CAPTURE FRESH_EXTERNAL_FROZEN PRODUCT_REPO");
string master = Path.GetFullPath(args[3]), product = Path.GetFullPath(args[4]);
Guard.Require(!Directory.Exists(master) && !File.Exists(master), "Fresh external combined Frozen required.");
await Freeze(Path.GetFullPath(args[0]), "inertia", Frozen.RawHash, Frozen.CallerRelative, Frozen.HostRelative, 668413783L, SnapshotDecoder.DecodeOriginalHost, Frozen.VerifyOriginal, Frozen.VerifyPdbDocuments);
await Freeze(Path.GetFullPath(args[1]), "manipulation", ManipFrozen.RawHash, ManipFrozen.CallerRelative, ManipFrozen.HostRelative, 289679781L, ManipSnapshotDecoder.DecodeOriginalHost, ManipFrozen.VerifyOriginal, ManipFrozen.VerifyPdbDocuments);
await Freeze(Path.GetFullPath(args[2]), "supplement", ThirdFrozen.RawHash, ThirdFrozen.CallerRelative, ThirdFrozen.HostRelative, ThirdFrozen.ExpandedLength, ThirdSnapshotDecoder.DecodeOriginalHost, ThirdFrozen.VerifyOriginal, ThirdFrozen.VerifyPdbDocuments);
string manifest = Path.Combine(master, "SHA256SUMS");
var inventory = Directory.GetFiles(master, "*", SearchOption.AllDirectories).Select(p => (file:p, relative:Path.GetRelativePath(master,p).Replace('\\','/'))).OrderBy(p => p.relative, StringComparer.Ordinal).Select(p => Guard.Hash(p.file) + "  " + p.relative);
File.WriteAllText(manifest, string.Join("\n", inventory) + "\n", new UTF8Encoding(false));
Console.WriteLine("SOURCE PREPARATION: root must independently review and pin combined FileListHash: " + Guard.Hash(manifest));
async Task Freeze(string original, string prefix, string rawHash, string callerRelative, string hostRelative, long decodedLength, Action<string,string> decode, Action<string> verifyOriginal, Action<string> verifyDocs)
{
string frozen = Path.Combine(master, prefix);
Guard.Require(Directory.Exists(original) && !Directory.Exists(frozen) && !File.Exists(frozen), "Existing genuine capture and fresh Frozen directory required.");
Guard.Require(!Guard.Under(frozen, product) && !Guard.Under(frozen, original) && !Guard.Under(original, frozen), "Frozen must be external to the repository and original capture.");
Guard.Require(Guard.Hash(Path.Combine(original, "genuine-full.raw.json")) == rawHash, "Pinned original full envelope required before any copy.");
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
    Guard.Require(Guard.Hash(destination) == file.Value && Guard.SameBytes(file.Key, destination), "Original capture byte-copy mismatch: " + file.Key);
}
string raw = Path.Combine(frozen, "capture/genuine-full.raw.json");
File.Copy(raw, Path.Combine(frozen, "derived/genuine-full.envelope.json"));
decode(raw, Path.Combine(frozen, "derived/genuine-full.rows.json"));
Guard.Require(new FileInfo(Path.Combine(frozen, "derived/genuine-full.rows.json")).Length == decodedLength, "Original independent expansion byte count required.");
var orderedIds = new List<string>();
using (var stream = File.OpenRead(Path.Combine(frozen, "derived/genuine-full.rows.json")))
{
    var iterator = JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(stream).GetAsyncEnumerator();
    try { while (await iterator.MoveNextAsync()) orderedIds.Add(iterator.Current.GetProperty("id").GetString()!); }
    finally { await iterator.DisposeAsync(); }
}
Guard.Save(Path.Combine(frozen, "derived/ordered-ids.json"), orderedIds);

var docs = new List<object>();
var originalSources = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (string assembly in new[] { callerRelative, hostRelative })
{
    string dll = Path.Combine(master, assembly);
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
        docs.Add(new { assembly, document = name, file = prefix + "/" + relative, sha256 = expected });
    }
}
Guard.Save(Path.Combine(frozen, "derived/pdb-documents.json"), docs);
Guard.Save(Path.Combine(frozen, "derived/original-pdb-source-inventory.json"), originalSources);
Guard.Save(Path.Combine(frozen, "derived/original-capture-inventory.json"), before.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => Path.GetRelativePath(original, p.Key).Replace('\\', '/'), p => p.Value));
verifyOriginal(master);
verifyDocs(master);
Guard.Require(Guard.Same(before, Guard.Inventory([original])), "Original capture changed during freeze.");
Guard.Require(originalSources.All(p => Guard.Hash(p.Key) == p.Value), "Original whole source documents changed before freeze completion.");
File.WriteAllText(Path.Combine(frozen, "PROVENANCE.md"), "Complete original genuine capture and unchanged caller/runtime/closure preserved; independent exact DAG decode; no actual-derived expectation. Root pins remain required.\n", new UTF8Encoding(false));
}
