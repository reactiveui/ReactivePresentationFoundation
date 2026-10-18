using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }
    static string Hash(byte[] value) => Convert.ToHexString(SHA256.HashData(value));
    static readonly string[] Targets = ["System.Windows.Controls.Control", "System.Windows.FrameworkContentElement", "System.Windows.Documents.TextElement", "System.Windows.Controls.ToolTip"];
    static readonly string[] ExpectedFiles = ["Control.cs", "Control.ContentAlignment.cs", "FrameworkContentElement.cs", "FrameworkContentElement.Names.cs", "Documents/TextElement.cs", "ToolTip.cs"];
    sealed record Range(int start, int end);
    public static int Main(string[] args)
    {
        try
        {
            Require(args.Length == 4, "Usage: InitializerScope NEWOUT ACTOR/PresentationFramework.dll matching.pdb ORIGINALPRODUCERROOT");
            string output = Path.GetFullPath(args[0]), dll = Path.GetFullPath(args[1]), pdb = Path.GetFullPath(args[2]);
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[3]));
            Require(!Directory.Exists(output) && !File.Exists(output), "NEWOUT already exists");
            Require(Path.GetFileName(dll) == "PresentationFramework.dll", "Unexpected module filename");
            var dllBytes = File.ReadAllBytes(dll); var pdbBytes = File.ReadAllBytes(pdb);
            using var pe = new PEReader(new MemoryStream(dllBytes, false));
            using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes, false));
            var md = pe.GetMetadataReader(); var pd = provider.GetMetadataReader();
            Require(md.GetString(md.GetAssemblyDefinition().Name) == "PresentationFramework", "Unexpected assembly identity");
            var header = pd.DebugMetadataHeader ?? throw new InvalidDataException("Missing portable PDB header");
            Require(header.Id.Length == 20, "Invalid PDB identity size");
            var id = new BlobContentId(header.Id); var entries = pe.ReadDebugDirectory();
            var codeViews = entries.Where(e => e.Type == DebugDirectoryEntryType.CodeView).ToArray();
            Require(codeViews.Length == 1, "Expected exactly one CodeView identity");
            var cv = pe.ReadCodeViewDebugDirectoryData(codeViews[0]);
            Require(cv.Guid == id.Guid && codeViews[0].Stamp == id.Stamp && cv.Age == 1, "PE/PDB GUID, stamp, or age mismatch");
            int idOffset = header.IdStartOffset;
            Require(idOffset >= 0 && idOffset <= pdbBytes.Length - 20 && pdbBytes.AsSpan(idOffset, 20).SequenceEqual(header.Id.AsSpan()), "Invalid PDB ID offset");
            var checksumImage = (byte[])pdbBytes.Clone(); Array.Clear(checksumImage, idOffset, 20);
            var checksum = SHA256.HashData(checksumImage);
            var checks = entries.Where(e => e.Type == DebugDirectoryEntryType.PdbChecksum).ToArray();
            Require(checks.Length > 0, "Missing PDB checksum");
            foreach (var entry in checks)
            {
                var expected = pe.ReadPdbChecksumDebugDirectoryData(entry);
                Require(expected.AlgorithmName == "SHA256" && expected.Checksum.SequenceEqual(checksum), "PDB checksum mismatch");
            }
            string TypeName(TypeDefinitionHandle handle)
            {
                var type = md.GetTypeDefinition(handle); var parent = type.GetDeclaringType();
                return parent.IsNil ? (md.GetString(type.Namespace) is var ns && ns.Length > 0 ? ns + "." : "") + md.GetString(type.Name) : TypeName(parent) + "+" + md.GetString(type.Name);
            }
            var foundTypes = new HashSet<string>(StringComparer.Ordinal);
            var cctors = Targets.ToDictionary(t => t, _ => 0, StringComparer.Ordinal);
            var callbacks = Targets.ToDictionary(t => t, _ => 0, StringComparer.Ordinal);
            var ranges = new SortedDictionary<string, List<Range>>(StringComparer.Ordinal);
            var methods = new List<object>();
            foreach (var th in md.TypeDefinitions)
            {
                string typeName = TypeName(th);
                string? owner = Targets.SingleOrDefault(t => typeName == t || typeName.StartsWith(t + "+", StringComparison.Ordinal));
                if (owner == null) continue;
                if (typeName == owner) Require(foundTypes.Add(owner), "Duplicate target type " + owner);
                foreach (var mh in md.GetTypeDefinition(th).GetMethods())
                {
                    var method = md.GetMethodDefinition(mh); string name = md.GetString(method.Name);
                    bool cctor = typeName == owner && name == ".cctor";
                    bool callback = typeName != owner && name.StartsWith("<.cctor>", StringComparison.Ordinal);
                    if (!cctor && !callback) continue;
                    if (cctor) { Require((method.Attributes & MethodAttributes.Static) != 0, "Nonstatic .cctor"); cctors[owner]++; }
                    else callbacks[owner]++;
                    Require(method.RelativeVirtualAddress != 0, "Selected method lacks RVA body");
                    var body = pe.GetMethodBody(method.RelativeVirtualAddress);
                    var il = body.GetILBytes() ?? throw new InvalidDataException("Unreadable IL");
                    Require(il.Length > 0, "Empty selected IL body");
                    var debug = pd.GetMethodDebugInformation(mh.ToDebugInformationHandle());
                    var points = new List<object>(); int visible = 0; int previousOffset = -1;
                    foreach (var point in debug.GetSequencePoints())
                    {
                        Require(point.Offset >= previousOffset && point.Offset >= 0 && point.Offset < il.Length, "Invalid sequence point IL offset");
                        previousOffset = point.Offset;
                        if (point.IsHidden) { points.Add(new { offset = point.Offset, hidden = true }); continue; }
                        var dh = point.Document.IsNil ? debug.Document : point.Document;
                        Require(!dh.IsNil, "Visible point has nil source document");
                        string document = pd.GetString(pd.GetDocument(dh).Name);
                        Require(Path.IsPathFullyQualified(document), "Source document is not absolute: " + document);
                        string absolute = Path.GetFullPath(document);
                        Require(absolute.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Source outside producer root: " + document);
                        string relative = Path.GetRelativePath(root, absolute).Replace('\\', '/');
                        Require(ExpectedFiles.Any(f => relative == "src/RPF.PresentationFramework/" + f), "Unexpected selected source: " + relative);
                        Require(point.StartLine > 0 && point.EndLine >= point.StartLine, "Invalid source line interval");
                        if (!ranges.TryGetValue(relative, out var list)) ranges.Add(relative, list = []);
                        list.Add(new Range(point.StartLine, point.EndLine)); visible++;
                        points.Add(new { offset = point.Offset, hidden = false, document, path = relative, startLine = point.StartLine, endLine = point.EndLine, startColumn = point.StartColumn, endColumn = point.EndColumn });
                    }
                    Require(visible > 0, "Selected method has no visible source points: " + typeName + "::" + name);
                    methods.Add(new { logicalOwner = owner, declaringType = typeName, name, token = "0x" + MetadataTokens.GetToken(mh).ToString("X8"), rva = method.RelativeVirtualAddress, ilLength = il.Length, ilSha256 = Hash(il), maxStack = body.MaxStack, localSignatureToken = MetadataTokens.GetToken(body.LocalSignature), exceptionRegionCount = body.ExceptionRegions.Length, sequencePoints = points });
                }
            }
            Require(foundTypes.Count == 4 && cctors.Values.All(n => n == 1), "Expected exactly four target .cctors");
            Require(callbacks[Targets[0]] == 2 && callbacks[Targets[1]] == 0 && callbacks[Targets[2]] == 1 && callbacks[Targets[3]] == 0, "Unexpected initializer callback census (expected Control=2, TextElement=1, others=0)");
            Require(methods.Count == 7, "Expected seven complete method bodies");
            Require(ranges.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(ExpectedFiles.Select(f => "src/RPF.PresentationFramework/" + f)), "Selected source document census differs from expected six files");
            var files = ranges.Select(pair =>
            {
                var merged = new List<Range>();
                foreach (var range in pair.Value.OrderBy(r => r.start).ThenBy(r => r.end))
                {
                    if (merged.Count > 0 && range.start <= merged[^1].end) merged[^1] = new Range(merged[^1].start, Math.Max(merged[^1].end, range.end));
                    else merged.Add(range);
                }
                return new { path = pair.Key, ranges = merged };
            }).ToArray();
            var options = new JsonSerializerOptions { WriteIndented = true };
            var selection = JsonSerializer.Serialize(new { files }, options);
            var receipt = JsonSerializer.Serialize(new { passed = true, dll, pdb, originalProducerRoot = root, moduleSha256 = Hash(dllBytes), pdbSha256 = Hash(pdbBytes), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), pdbGuid = id.Guid, pdbStamp = id.Stamp, pdbAge = cv.Age, pdbChecksum = Convert.ToHexString(checksum), cctors, callbacks, methodCount = methods.Count, methods, files, caveat = "All visible sequence points of complete selected method bodies are included. Hidden points, generated cache paths and branches may have no independent source anchor; source range selection does not prove per-branch or whole-method execution coverage." }, options);
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "scope.json"), selection);
            File.WriteAllText(Path.Combine(output, "receipt.json"), receipt);
            Console.WriteLine(receipt); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(JsonSerializer.Serialize(new { passed = false, error = error.Message, errorType = error.GetType().Name })); return 1; }
    }
}
