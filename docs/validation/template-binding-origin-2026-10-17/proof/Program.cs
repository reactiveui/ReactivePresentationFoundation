using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length != 5) throw new Exception("Usage: Proof producer-comparisons.tsv changed-lines.json coverage.cobertura.xml changed-code-coverage.json output.json");
void Require(bool ok, string why) { if (!ok) throw new Exception(why); }
string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
using var manifest = JsonDocument.Parse(File.ReadAllText(args[1]));
using var gate = JsonDocument.Parse(File.ReadAllText(args[3]));
var report = XDocument.Load(args[2]);
Require(Hash(args[2]) == gate.RootElement.GetProperty("reportSha256").GetString(), "Gate report hash mismatch");
var pairs = File.ReadAllLines(args[0]).Where(x => x.Length > 0).Select(x => x.Split('\t')).ToArray();
Dictionary<string, string> ReadSnapshot(string path) => File.ReadAllLines(path).Where(l => l.Length > 0).ToDictionary(l => l[66..], l => l[..64].ToUpperInvariant(), StringComparer.Ordinal);
var snapshotDirectory = Path.GetDirectoryName(Path.GetFullPath(args[0]))!;
var beforePath = Path.Combine(snapshotDirectory, "before.sha256");
var restoredPath = Path.Combine(snapshotDirectory, "restored.sha256");
var before = ReadSnapshot(beforePath);
var restored = ReadSnapshot(restoredPath);
var artifacts = new List<object>();
var points = new List<(string File, int Line, string Method, string Type, string Dll, int Offset, int EndLine)>();
foreach (var pair in pairs) {
    Require(pair.Length == 2, "Invalid comparison manifest");
    var runner = pair[0].EndsWith(".orig") ? pair[0][..^5] : pair[0];
    var producerHash = Hash(pair[1]);
    Require(before.TryGetValue(pair[0], out var originalHash) && originalHash == producerHash, "Recorded original/producer mismatch: " + pair[1]);
    Require(restored.TryGetValue(runner, out var restoredHash) && restoredHash == producerHash, "Recorded restored/producer mismatch: " + runner);
    Require(Hash(runner) == producerHash, "Current restored runner/producer mismatch: " + runner);
    artifacts.Add(new { recordedOriginal = pair[0], producer = pair[1], runner, sha256 = producerHash, beforeOriginalSha256 = originalHash, restoredSnapshotSha256 = restoredHash });
}
var modules = new List<object>();
foreach (var pair in pairs.Where(p => p[1].EndsWith(".dll"))) {
    var dll = pair[1]; var pdb = Path.ChangeExtension(dll, ".pdb");
    using var pe = new PEReader(File.OpenRead(dll));
    using var pp = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
    var md = pe.GetMetadataReader(); var pd = pp.GetMetadataReader();
    var id = new BlobContentId(pd.DebugMetadataHeader!.Id);
    var entries = pe.ReadDebugDirectory();
    Require(entries.Where(e => e.Type == DebugDirectoryEntryType.CodeView).Any(e => {
        var cv = pe.ReadCodeViewDebugDirectoryData(e); return cv.Guid == id.Guid && e.Stamp == id.Stamp && cv.Age == 1;
    }), "DLL/PDB identity mismatch: " + dll);
    Require(entries.Any(e => e.Type == DebugDirectoryEntryType.PdbChecksum), "Missing PDB checksum: " + dll);
    var pdbBytesForChecksum = File.ReadAllBytes(pdb);
    var idOffset = pd.DebugMetadataHeader.IdStartOffset;
    Require(pd.DebugMetadataHeader.Id.Length == 20 && idOffset >= 0 && idOffset <= pdbBytesForChecksum.Length - 20, "Invalid portable PDB id offset");
    Require(pdbBytesForChecksum.AsSpan(idOffset, 20).SequenceEqual(pd.DebugMetadataHeader.Id.AsSpan()), "Portable PDB id bytes/metadata offset mismatch");
    // Deterministic portable PDB checksums cover the serialized image with the
    // reserved 20-byte content-id slot still zero, before Roslyn patches the id.
    Array.Clear(pdbBytesForChecksum, idOffset, 20);
    var deterministicPdbChecksum = SHA256.HashData(pdbBytesForChecksum);
    foreach (var entry in entries.Where(e => e.Type == DebugDirectoryEntryType.PdbChecksum)) {
        var c = pe.ReadPdbChecksumDebugDirectoryData(entry);
        Require(c.AlgorithmName == "SHA256", "Unsupported PDB checksum");
        Require(c.Checksum.SequenceEqual(deterministicPdbChecksum), "Deterministic portable PDB checksum mismatch: " + pdb);
    }
    modules.Add(new { dll, pdb, mvid = md.GetGuid(md.GetModuleDefinition().Mvid), pdbGuid = id.Guid, pdbStamp = id.Stamp, pdbIdOffset = idOffset, deterministicPdbChecksum = Convert.ToHexString(deterministicPdbChecksum) });
    string TypeName(TypeDefinitionHandle h) {
        var t = md.GetTypeDefinition(h); var parent = t.GetDeclaringType();
        return parent.IsNil ? (md.GetString(t.Namespace) is var ns && ns.Length > 0 ? ns + "." : "") + md.GetString(t.Name) : TypeName(parent) + "+" + md.GetString(t.Name);
    }
    foreach (var mh in md.MethodDefinitions) {
        var m = md.GetMethodDefinition(mh);
        var debug = pd.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(mh)));
        foreach (var sp in debug.GetSequencePoints()) {
            if (sp.IsHidden) continue;
            var dh = sp.Document.IsNil ? debug.Document : sp.Document;
            if (dh.IsNil) continue;
            var doc = pd.GetDocument(dh); var path = pd.GetString(doc.Name).Replace('\\', '/');
            var selected = manifest.RootElement.GetProperty("files").EnumerateArray().FirstOrDefault(f => path.EndsWith("/" + f.GetProperty("path").GetString()));
            if (selected.ValueKind == JsonValueKind.Undefined) continue;
            var algorithm = pd.GetGuid(doc.HashAlgorithm);
            var bytes = File.ReadAllBytes(path);
            var checksum = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes) : algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) : throw new Exception("Unsupported document hash");
            Require(pd.GetBlobBytes(doc.Hash).SequenceEqual(checksum), "PDB/source checksum mismatch: " + path);
            if (!selected.GetProperty("ranges").EnumerateArray().Any(r => sp.StartLine >= r.GetProperty("start").GetInt32() && sp.StartLine <= r.GetProperty("end").GetInt32())) continue;
            points.Add((path, sp.StartLine, md.GetString(m.Name), TypeName(m.GetDeclaringType()), dll, sp.Offset, sp.EndLine));
        }
    }
}
foreach (var p in points) {
    var classes = report.Descendants("class").Where(c => (string?)c.Attribute("filename") == p.File && ((string?)c.Attribute("name"))?.Replace('/', '+') == p.Type);
    var lines = classes.Elements("methods").Elements("method").Where(m => (string?)m.Attribute("name") == p.Method).Elements("lines").Elements("line").Where(l => (int?)l.Attribute("number") == p.Line).ToArray();
    Require(lines.Length > 0 && lines.All(l => (int)l.Attribute("hits")! > 0), $"Missing/uncovered point: {p.File}:{p.Line} {p.Type}.{p.Method}");
}
foreach (var f in gate.RootElement.GetProperty("files").EnumerateArray()) {
    var path = f.GetProperty("path").GetString()!;
    Require(Hash(path) == f.GetProperty("sourceSha256").GetString(), "Gate source hash mismatch");
    var expected = points.Where(p => p.File == path).Select(p => p.Line).Distinct().Order().ToArray();
    var reported = f.GetProperty("executableLines").EnumerateArray().Select(l => l.GetProperty("number").GetInt32()).Order().ToArray();
    Require(expected.Length > 0 && expected.SequenceEqual(reported), "PDB/gate line set mismatch: " + path);
}
foreach (var name in new[] { "get_IsTemplateBinding", "set_IsTemplateBinding" })
    Require(points.Any(p => p.Method == name && p.File.EndsWith("/BindingExpression.cs") && p.Line == 123), "Missing bool accessor point: " + name);
File.WriteAllText(args[4], JsonSerializer.Serialize(new { passed = true, reportSha256 = Hash(args[2]), beforeSnapshotSha256 = Hash(beforePath), restoredSnapshotSha256 = Hash(restoredPath), artifacts, modules, points = points.Select(p => new { file = p.File, line = p.Line, method = p.Method, type = p.Type, dll = p.Dll, ilOffset = p.Offset, endLine = p.EndLine }) }, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"PASS: {points.Count} visible changed sequence points; {points.Select(p => (p.File, p.Line)).Distinct().Count()} distinct lines; both bool accessors covered");
