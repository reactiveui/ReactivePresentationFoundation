using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: PackV61 <repository-root> <new-output-directory>");
string root = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException($"Refusing existing output: {output}");
var fixtures = new[]
{
    new Fixture("Context", "XamlSchemaContextParity", "records/canonical-caller", "records/official.json", "records/caller-sha256.txt", "ContextParityCases", 157, "f15c1637f7a0837b2e2a571b5271efc890a3daf7b788d583ad980dcf3d16f8c9"),
    new Fixture("Type", "XamlTypeParity", "records/canonical-caller-v58", "records/oracle-frozen-v58.json", "records/frozen-v58.json", "Rpf.XamlTypeParity.TypeParityCases", 1082, "94d43fe58192eb2178374e3578a176e79018b02d1eabd0582efd05f559b91421"),
    new Fixture("Member", "XamlMemberParity", "records/canonical-caller-v4", "records/genuine-attempt15.json", "records/caller-frozen-v4.sha256", "XamlMemberParityV43.MemberParityCases", 183, "606b9dcc0224b73b3b4f1478fa6874e29f6f45d89ff9ac6261444f2fdaf36136"),
    new Fixture("Invocation", "XamlInvocationParity", "records/canonical-caller", "records/official.json", "records/caller-sha256.txt", "Rpf.Xaml.InvocationParity.InvocationParityCases", 101, "534128a0e0c2de56445fe98c287657fc4551c4d76d3bc402e0b47b8e65492621"),
    new Fixture("Names", "XamlNamesDefinitionsParity", "records/v4/canonical-caller", "records/v4/genuine-observations.json", "records/v4/frozen-caller.sha256", "XamlNamesDefinitionsParity.Fixtures.NamesDefinitionsParityCases", 435, "6a27a89c0ec7d8637c833dae7c9c30901ebeb0ac91c7b9c4043a43d853a7548e"),
    new Fixture("Reader", "XamlReaderLoaderParity", "records/frozen-caller/Oracle", "records/oracle-10.0.12.json", "records/caller.sha256", "Rpf.Xaml.ReaderLoaderParity.ReaderLoaderParityCases", 42, "098bdb390c9d6b0ef0e8c3a15c73c5fbba1f702aa6c7c98a90ec50fb84bf7f09"),
    new Fixture("Supplement", "XamlSchemaContextParity", "records/supplement-v4/canonical-caller", "records/supplement-v4/official.json", "records/supplement-v4/caller-sha256.txt", "ContextSupplementCases", 4296, "8fbe0d29ed67dfe2f1d6515d4fd1a221bacdb8e0f651d6953fd4bacc55eac5ac")
};
string Source(Fixture f, string path) => Path.Combine(root, "validation", f.Owner, path);
string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
string FileHash(string path) => Hash(File.ReadAllBytes(path));
string Relative(string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
var tracked = new SortedSet<string>(StringComparer.Ordinal);
foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "artifacts/schema-fixtures-v54/callers"), "*", SearchOption.AllDirectories)) tracked.Add(path);
foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "validation/XamlSchemaFoundationParity/Pack"), "*", SearchOption.TopDirectoryOnly)) tracked.Add(path);
foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "validation/XamlSchemaFoundationParity/PackV61"), "*", SearchOption.TopDirectoryOnly)) tracked.Add(path);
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
string records = Path.Combine(root, "validation/XamlSchemaFoundationParity/records/fixture-package-v61");
Directory.CreateDirectory(records);
string beforeReceipt = Path.Combine(records, "source-archive-before.sha256");
if (File.Exists(beforeReceipt)) throw new IOException($"Refusing existing receipt: {beforeReceipt}");
File.WriteAllLines(beforeReceipt, before.Select(p => $"{p.Value}  {p.Key}"));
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
    string expectedPdb;
    if (f.Receipt.EndsWith(".json", StringComparison.Ordinal))
    {
        using var ownerReceipt = JsonDocument.Parse(File.ReadAllBytes(Source(f, f.Receipt)));
        var r = ownerReceipt.RootElement;
        expectedPdb = r.GetProperty("pdbSha256").GetString()!;
        if (r.GetProperty("callerSha256").GetString() != dllHash || r.GetProperty("oracleSha256").GetString() != oracleHash ||
            r.GetProperty("rows").GetInt32() != f.Rows || r.GetProperty("callerArchive").GetString() != Relative(archiveDll) ||
            r.GetProperty("pdbArchive").GetString() != Relative(archivePdb) || r.GetProperty("oracle").GetString() != Relative(sourceOracle))
            throw new InvalidDataException($"{f.Name}: frozen JSON receipt mismatch");
        if (expectedPdb != "c816df42cda50cda32e3636e41450325ed11d55d2f9456ed07100cc29ee63a56" || oracleHash != "991b21b939d3e29229a3bfa6340e7210eaac8b1f25141b52cb790c36854ae710")
            throw new InvalidDataException("Type: frozen v58 PDB/oracle pins mismatch");
    }
    else
    {
        var receipt = File.ReadAllLines(Source(f, f.Receipt)).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries)).Where(a => a.Length == 2).ToArray();
        var dllReceipt = receipt.Single(a => a[1].EndsWith(".dll", StringComparison.Ordinal) && a[0] == dllHash);
        expectedPdb = receipt.Single(a => a[1] == Path.ChangeExtension(dllReceipt[1], ".pdb"))[0];
        foreach (var r in receipt)
            if (r[1] == Relative(archiveDll) || r[1] == Relative(archivePdb) || r[1] == Relative(sourceOracle))
                if (FileHash(Path.Combine(root, r[1])) != r[0]) throw new InvalidDataException($"{f.Name}: receipt mismatch {r[1]}");
    }
    if (pdbHash != expectedPdb) throw new InvalidDataException($"{f.Name}: PDB differs from owner receipt");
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
File.WriteAllLines(Path.Combine(records, "source-archive-after.sha256"), after.Select(p => $"{p.Value}  {p.Key}"));
if (!before.SequenceEqual(after)) throw new InvalidDataException("Source/archive fingerprints changed during packaging");
if (fixtures.Sum(f => f.Rows) != 6296) throw new InvalidDataException("Total rows mismatch");
File.WriteAllText(Path.Combine(output, "fixture-specs.json"), JsonSerializer.Serialize(specs, jsonOptions) + "\n");
File.WriteAllText(Path.Combine(output, "package-manifest.json"), JsonSerializer.Serialize(new { fixtureCount = fixtures.Length, oracleRows = fixtures.Sum(f => f.Rows), fixtures = manifest, before, after, sourcesUnchanged = true }, jsonOptions) + "\n");
File.WriteAllLines(Path.Combine(records, "oracle-rows.tsv"), new[] { "Fixture\tOracleRows" }.Concat(fixtures.Select(f => $"{f.Name}\t{f.Rows}")).Append($"TOTAL\t{fixtures.Sum(f => f.Rows)}"));
File.WriteAllLines(Path.Combine(records, "package.sha256"), Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(p => $"{FileHash(p)}  {Relative(p)}"));
Console.WriteLine($"PASS: {fixtures.Length} immutable callers / {fixtures.Sum(f => f.Rows)} rows; sources and archives unchanged.");
record Fixture(string Name, string Owner, string Archive, string Oracle, string Receipt, string Entry, int Rows, string DllHash);
