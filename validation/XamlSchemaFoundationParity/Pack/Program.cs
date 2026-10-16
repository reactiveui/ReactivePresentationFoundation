using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: Pack <repository-root> <new-output-directory>");
string root = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException($"Refusing existing output: {output}");
var fixtures = new[]
{
    new Fixture("Context", "XamlSchemaContextParity", "records/canonical-caller", "records/official.json", "records/caller-sha256.txt", "ContextParityCases", 157, "f15c1637f7a0837b2e2a571b5271efc890a3daf7b788d583ad980dcf3d16f8c9"),
    new Fixture("Type", "XamlTypeParity", "records/canonical-caller-v54", "records/oracle-frozen-v54.json", "records/caller-frozen-v54.sha256", "Rpf.XamlTypeParity.TypeParityCases", 1047, "718d60b7e8965989a08b9a26fcbca63d2db61d6e88872411dec52c3bcd7c21d5"),
    new Fixture("Member", "XamlMemberParity", "records/canonical-caller-v4", "records/genuine-attempt15.json", "records/caller-frozen-v4.sha256", "XamlMemberParityV43.MemberParityCases", 183, "606b9dcc0224b73b3b4f1478fa6874e29f6f45d89ff9ac6261444f2fdaf36136"),
    new Fixture("Invocation", "XamlInvocationParity", "records/canonical-caller", "records/official.json", "records/caller-sha256.txt", "Rpf.Xaml.InvocationParity.InvocationParityCases", 101, "534128a0e0c2de56445fe98c287657fc4551c4d76d3bc402e0b47b8e65492621"),
    new Fixture("Names", "XamlNamesDefinitionsParity", "records/v4/canonical-caller", "records/v4/genuine-observations.json", "records/v4/frozen-caller.sha256", "XamlNamesDefinitionsParity.Fixtures.NamesDefinitionsParityCases", 435, "6a27a89c0ec7d8637c833dae7c9c30901ebeb0ac91c7b9c4043a43d853a7548e"),
    new Fixture("Reader", "XamlReaderLoaderParity", "records/frozen-caller/Oracle", "records/oracle-10.0.12.json", "records/caller.sha256", "Rpf.Xaml.ReaderLoaderParity.ReaderLoaderParityCases", 42, "098bdb390c9d6b0ef0e8c3a15c73c5fbba1f702aa6c7c98a90ec50fb84bf7f09"),
    new Fixture("Supplement", "XamlSchemaContextParity", "records/supplement-v3/canonical-caller", "records/supplement-v3/official.json", "records/supplement-v3/caller-sha256.txt", "ContextSupplementCases", 145, "d67fe80f335acb896e56d91b624e7a5937a4ff710b37437cf5810724e58e5bcc")
};
string Source(Fixture f, string path) => Path.Combine(root, "validation", f.Owner, path);
string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
string FileHash(string path) => Hash(File.ReadAllBytes(path));
string Relative(string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
var tracked = new SortedSet<string>(StringComparer.Ordinal);
foreach (var f in fixtures)
{
    foreach (string path in new[] { f.Archive + ".dll.gz", f.Archive + ".pdb.gz", f.Oracle, f.Receipt }) tracked.Add(Source(f, path));
    foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "validation", f.Owner), "*", SearchOption.AllDirectories))
    {
        string rel = Relative(path);
        if ((path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".csproj", StringComparison.Ordinal)) &&
            !rel.Split('/').Any(p => p is "records" or "obj" || p.StartsWith("bin", StringComparison.Ordinal))) tracked.Add(path);
    }
}
var before = tracked.ToDictionary(Relative, FileHash, StringComparer.Ordinal);
Directory.CreateDirectory(output);
var specs = new List<object>();
var manifest = new List<object>();
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
foreach (var f in fixtures)
{
    string archiveDll = Source(f, f.Archive + ".dll.gz"), archivePdb = Source(f, f.Archive + ".pdb.gz"), sourceOracle = Source(f, f.Oracle);
    byte[] Inflate(string path) { using var input = File.OpenRead(path); using var gzip = new GZipStream(input, CompressionMode.Decompress); using var memory = new MemoryStream(); gzip.CopyTo(memory); return memory.ToArray(); }
    byte[] dllBytes = Inflate(archiveDll), pdbBytes = Inflate(archivePdb), oracleBytes = File.ReadAllBytes(sourceOracle);
    string dllHash = Hash(dllBytes), pdbHash = Hash(pdbBytes), oracleHash = Hash(oracleBytes);
    if (dllHash != f.DllHash) throw new InvalidDataException($"{f.Name}: unexpected DLL SHA256 {dllHash}");
    var receipt = File.ReadAllLines(Source(f, f.Receipt)).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries)).Where(a => a.Length == 2).ToArray();
    var dllReceipt = receipt.Single(a => a[1].EndsWith(".dll", StringComparison.Ordinal) && a[0] == dllHash);
    string expectedPdb = receipt.Single(a => a[1] == Path.ChangeExtension(dllReceipt[1], ".pdb"))[0];
    if (pdbHash != expectedPdb) throw new InvalidDataException($"{f.Name}: PDB differs from owner receipt");
    foreach (var r in receipt)
        if (r[1] == Relative(archiveDll) || r[1] == Relative(archivePdb) || r[1] == Relative(sourceOracle))
            if (FileHash(Path.Combine(root, r[1])) != r[0]) throw new InvalidDataException($"{f.Name}: receipt mismatch {r[1]}");
    using var pe = new PEReader(new MemoryStream(dllBytes));
    var metadata = pe.GetMetadataReader();
    string assemblyName = metadata.GetString(metadata.GetAssemblyDefinition().Name);
    Guid mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
    if (Path.GetFileName(assemblyName) != assemblyName) throw new InvalidDataException("Unsafe assembly name");
    using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes));
    var pdb = provider.GetMetadataReader();
    var pdbId = new BlobContentId(pdb.DebugMetadataHeader!.Id);
    var debugEntry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
    var codeView = pe.ReadCodeViewDebugDirectoryData(debugEntry);
    if (codeView.Guid != pdbId.Guid || debugEntry.Stamp != pdbId.Stamp || codeView.Age != 1)
        throw new InvalidDataException($"{f.Name}: portable PDB identity mismatch");
    using var oracle = JsonDocument.Parse(oracleBytes);
    if (oracle.RootElement.ValueKind != JsonValueKind.Object || oracle.RootElement.EnumerateObject().Count() != f.Rows)
        throw new InvalidDataException($"{f.Name}: expected {f.Rows} oracle rows");
    string directory = Path.Combine(output, f.Name);
    Directory.CreateDirectory(directory);
    string dllPath = Path.Combine(directory, assemblyName + ".dll"), pdbPath = Path.Combine(directory, assemblyName + ".pdb"), oraclePath = Path.Combine(directory, "oracle.json");
    void WriteNew(string path, byte[] bytes) { using var stream = new FileStream(path, FileMode.CreateNew); stream.Write(bytes); }
    WriteNew(dllPath, dllBytes); WriteNew(pdbPath, pdbBytes); WriteNew(oraclePath, oracleBytes);
    if (FileHash(dllPath) != dllHash || FileHash(pdbPath) != pdbHash || FileHash(oraclePath) != oracleHash) throw new InvalidDataException("Copied bytes differ");
    specs.Add(new { name = f.Name, dll = Path.GetRelativePath(output, dllPath), entry = f.Entry, oracle = Path.GetRelativePath(output, oraclePath), actualCallbacks = f.Name == "Invocation" });
    manifest.Add(new { name = f.Name, rows = f.Rows, assemblyName, mvid, pdbGuid = pdbId.Guid, pdbStamp = pdbId.Stamp,
        source = new { dllArchive = Relative(archiveDll), dllArchiveSha256 = FileHash(archiveDll), pdbArchive = Relative(archivePdb), pdbArchiveSha256 = FileHash(archivePdb), oracle = Relative(sourceOracle), oracleSha256 = oracleHash, receipt = Relative(Source(f, f.Receipt)), receiptSha256 = FileHash(Source(f, f.Receipt)) },
        copied = new { dll = Relative(dllPath), dllSha256 = dllHash, pdb = Relative(pdbPath), pdbSha256 = pdbHash, oracle = Relative(oraclePath), oracleSha256 = oracleHash }, originalDllSha256 = dllHash, originalPdbSha256 = pdbHash, pdbReceiptSha256 = expectedPdb });
    Console.WriteLine($"{f.Name}: {assemblyName}, {f.Rows} rows, MVID {mvid}, DLL/PDB/oracle verified");
}
var after = tracked.ToDictionary(Relative, FileHash, StringComparer.Ordinal);
if (!before.SequenceEqual(after)) throw new InvalidDataException("Source/archive fingerprints changed during packaging");
if (fixtures.Sum(f => f.Rows) != 2110) throw new InvalidDataException("Total rows mismatch");
File.WriteAllText(Path.Combine(output, "fixture-specs.json"), JsonSerializer.Serialize(specs, jsonOptions) + "\n");
File.WriteAllText(Path.Combine(output, "package-manifest.json"), JsonSerializer.Serialize(new { fixtureCount = fixtures.Length, oracleRows = fixtures.Sum(f => f.Rows), fixtures = manifest, before, after, sourcesUnchanged = true }, jsonOptions) + "\n");
Console.WriteLine($"PASS: {fixtures.Length} immutable callers / {fixtures.Sum(f => f.Rows)} rows; sources and archives unchanged.");
record Fixture(string Name, string Owner, string Archive, string Oracle, string Receipt, string Entry, int Rows, string DllHash);
