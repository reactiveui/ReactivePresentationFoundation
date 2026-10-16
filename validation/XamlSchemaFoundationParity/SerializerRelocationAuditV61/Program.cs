using System.Buffers.Binary;
using System.Formats.Tar;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length != 2 && args.Length != 4)
    throw new ArgumentException("Usage: SerializerRelocationAuditV61 <repo> <output.json> [<new own-product DLL> <matching portable PDB>]");
var repo = Path.GetFullPath(args[0]);
var archivePath = Path.Combine(repo, "validation/XamlSchemaContextParity/records/serializer-relocation/before-source.tar.gz");
var legacy = new[] { "src/RPF.System.Xaml/Markup/ValueSerializer.cs", "src/RPF.System.Xaml/Markup/ValueSerializer.Adapters.cs", "src/RPF.System.Xaml/Markup/ValueSerializer.Discovery.cs" };
const string templatePath = "schema/value-serializer.cs.template";
const string generatedPath = "src/RPF.System.Xaml/obj/Release/net10.0/WpfEventApi.g.cs";
const string oldNamespace = "namespace System.Windows.Markup;";
const string newNamespace = "namespace System.Xaml.Internal;";
const string addedImport = "using System.Windows.Markup;\n";
const string oldCall = "ValueSerializerRuntime.GetSerializerFor";
const string newCall = "global::System.Xaml.Internal." + oldCall;
string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
byte[] Current(string path) => File.ReadAllBytes(Path.Combine(repo, path));
string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);
void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
var archived = new Dictionary<string, byte[]>();
using (var gzip = new GZipStream(File.OpenRead(archivePath), CompressionMode.Decompress))
using (var tar = new TarReader(gzip))
    while (tar.GetNextEntry() is { } entry)
        if (entry.DataStream is { } stream)
        { using var bytes = new MemoryStream(); stream.CopyTo(bytes); archived.Add(entry.Name, bytes.ToArray()); }
var sourceRows = legacy.Select(path =>
{
    var before = archived[path]; var after = Current(path); var text = Text(after);
    Require(text.Split(addedImport).Length == 2 && text.Split(newNamespace).Length == 2, "Unexpected relocation shape: " + path);
    var restored = Encoding.UTF8.GetBytes(text.Replace(addedImport, "", StringComparison.Ordinal).Replace(newNamespace, oldNamespace, StringComparison.Ordinal));
    Require(before.SequenceEqual(restored), "Byte-for-byte restoration failed: " + path);
    var lines = text.Split('\n');
    var changedLines = lines.Select((line, index) => (line, index)).Where(x => x.line == addedImport.TrimEnd('\n') || x.line == newNamespace).Select(x => x.index + 1).ToArray();
    return new SourceRow(path, Hash(before), Hash(after), Hash(restored), true, changedLines);
}).ToArray();
var templateBefore = Text(archived[templatePath]); var templateAfter = Text(Current(templatePath));
Require(templateAfter.Split(newCall).Length - 1 == 4, "Expected exactly four qualified template calls.");
Require(templateBefore == templateAfter.Replace(newCall, oldCall, StringComparison.Ordinal), "Template contains other changes.");
var generated = Text(Current(generatedPath));
Require(generated.Contains(templateAfter, StringComparison.Ordinal), "Generated file does not contain exact current template text.");
var callRows = generated.Split('\n').Select((text, index) => (text, index)).Where(x => x.text.Contains(newCall, StringComparison.Ordinal))
    .Select(x => new CallRow(x.index + 1, x.text, x.text.Replace(newCall, oldCall, StringComparison.Ordinal))).ToArray();
Require(callRows.Length == 4, "Expected exactly four generated qualified calls.");
object? actual = null;
if (args.Length == 4)
{
    var dllPath = Path.GetFullPath(args[2]); var pdbPath = Path.GetFullPath(args[3]);
    using var pe = new PEReader(File.OpenRead(dllPath)); var md = pe.GetMetadataReader();
    using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath)); var pdb = provider.GetMetadataReader();
    var id = pdb.DebugMetadataHeader!.Id.ToArray(); var guid = new Guid(id.AsSpan(0, 16)); var stamp = BinaryPrimitives.ReadUInt32LittleEndian(id.AsSpan(16, 4));
    var codeViews = pe.ReadDebugDirectory().Where(x => x.Type == DebugDirectoryEntryType.CodeView).Select(x => { var cv = pe.ReadCodeViewDebugDirectoryData(x); return new { cv.Path, cv.Guid, cv.Age, x.Stamp, Matches = cv.Guid == guid && cv.Age == 1 && x.Stamp == stamp }; }).ToArray();
    Require(codeViews.Length == 1 && codeViews[0].Matches, "PE CodeView does not match portable PDB.");
    string Document(DocumentHandle h) => h.IsNil ? "" : pdb.GetString(pdb.GetDocument(h).Name);
    var points = md.MethodDefinitions.SelectMany(h =>
    {
        var method = md.GetMethodDefinition(h); var type = md.GetTypeDefinition(method.GetDeclaringType()); var debug = pdb.GetMethodDebugInformation(h.ToDebugInformationHandle());
        return debug.GetSequencePoints().Where(p => !p.IsHidden).Select(p => new Point("0x" + MetadataTokens.GetToken(h).ToString("X8"), md.GetString(type.Namespace) + "." + md.GetString(type.Name), md.GetString(method.Name), Document(p.Document.IsNil ? debug.Document : p.Document), p.Offset, p.StartLine, p.StartColumn, p.EndLine, p.EndColumn));
    }).ToArray();
    var docs = sourceRows.Select(x => x.Path).Append(generatedPath).Select(path =>
    {
        var handles = pdb.Documents.Where(h => Path.GetFileName(Document(h)) == Path.GetFileName(path)).ToArray();
        Require(handles.Length == 1, "Expected unique PDB document for " + path);
        var doc = pdb.GetDocument(handles[0]);
        Require(pdb.GetGuid(doc.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16"), "Expected SHA256 PDB source checksum.");
        var checksum = Convert.ToHexString(pdb.GetBlobBytes(doc.Hash));
        Require(checksum == Hash(Current(path)), "Actor source checksum is stale for " + path);
        return new { Path = path, PdbDocument = Document(handles[0]), Sha256 = checksum, MatchesCurrentSource = true };
    }).ToArray();
    var legacySpans = sourceRows.Select(row =>
    {
        var ownPoints = points.Where(p => Path.GetFileName(p.Document) == Path.GetFileName(row.Path)).ToArray();
        Require(ownPoints.Length > 0, "No visible sequence points to bind relocated legacy file: " + row.Path);
        var intersections = ownPoints.Where(p => row.ChangedCurrentLines.Any(line => p.StartLine <= line && p.EndLine >= line)).ToArray();
        Require(intersections.Length == 0, "Changed namespace/import overlaps executable span: " + row.Path);
        return new { row.Path, row.ChangedCurrentLines, VisibleSequencePointCount = ownPoints.Length, ChangedSpanIntersections = intersections, Decision = "NAMESPACE_AND_IMPORT_ONLY; UNCHANGED_EXECUTABLE_SOURCE_BYTES; NO_CHANGED_VISIBLE_SEQUENCE_POINT" };
    }).ToArray();
    var generatedSpans = callRows.Select(row =>
    {
        var matches = points.Where(p => Path.GetFileName(p.Document) == Path.GetFileName(generatedPath) && p.StartLine <= row.Line && p.EndLine >= row.Line).ToArray();
        Require(matches.Length > 0, "Changed emitted call lacks visible sequence point: " + row.Line);
        return new { row.Line, row.CurrentText, row.BeforeText, SequencePoints = matches, Decision = "CHANGED_EXECUTABLE_SPAN_REQUIRES_COVERAGE" };
    }).ToArray();
    actual = new { Dll = dllPath, DllSha256 = Hash(File.ReadAllBytes(dllPath)), Pdb = pdbPath, PdbSha256 = Hash(File.ReadAllBytes(pdbPath)), Mvid = md.GetGuid(md.GetModuleDefinition().Mvid), PortablePdbId = Convert.ToHexString(id), CodeView = codeViews, Documents = docs, LegacyChangedSpans = legacySpans, GeneratedChangedExecutableSpans = generatedSpans };
}
var report = new
{
    Scope = "Independent relocation source and optional own-product PE/PDB changed-span audit. No Microsoft private IL. This is not coverage measurement or a full-file coverage claim.",
    BeforeArchive = archivePath, BeforeArchiveSha256 = Hash(File.ReadAllBytes(archivePath)),
    LegacyFiles = sourceRows,
    LegacyDecision = "Removing exactly one added import and restoring exactly one namespace declaration restores each archived file byte for byte; executable source text unchanged.",
    Template = new { Path = templatePath, BeforeSha256 = Hash(archived[templatePath]), CurrentSha256 = Hash(Current(templatePath)), ExactlyFourQualifierChangesOnly = true },
    Generated = new { Path = generatedPath, Sha256 = Hash(Current(generatedPath)), ExactTemplateContained = true, CompleteChangedExecutableCallLines = callRows },
    ActualActorStatus = actual is null ? "PENDING_NEW_ACTOR_PE_AND_MATCHING_PORTABLE_PDB; OLD_V51_ACTOR_INELIGIBLE" : "MATCHED_PE_PDB_AND_CURRENT_SOURCE_CHECKSUMS; CHANGED_SPANS_MAPPED; COVERAGE_PENDING_ROOT_REPORT",
    ActualActor = actual,
    PendingRequirements = actual is null ? new[] { "New own-product actor DLL and matching portable PDB built after relocation and regeneration", "All four source document SHA256 checksums must equal audited current bytes", "Namespace/import lines must intersect no visible sequence points", "Four generated call spans must map to visible sequence points and root coverage report" } : new[] { "Root coverage report must cover all four mapped changed executable spans" },
};
File.WriteAllText(args[1], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine(report.ActualActorStatus);
Console.WriteLine("Legacy files restored byte-for-byte: 3; qualified template/generated calls: 4.");
record SourceRow(string Path, string BeforeSha256, string CurrentSha256, string RestoredSha256, bool RestoredBytesExactlyEqual, int[] ChangedCurrentLines);
record CallRow(int Line, string CurrentText, string BeforeText);
record Point(string MethodToken, string Type, string Method, string Document, int IlOffset, int StartLine, int StartColumn, int EndLine, int EndColumn);
