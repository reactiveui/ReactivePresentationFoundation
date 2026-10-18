using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    const string Target = "System.Windows.Media.Colors";
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    sealed record Interval(int Start, int End);
    public static int Main(string[] args)
    {
        try
        {
            Require(args.Length == 5, "Usage: ColorsScope NEWOUT PresentationCore.dll matching.pdb ORIGINALPRODUCERROOT CoverageScope.json");
            string output = Path.GetFullPath(args[0]), dll = Path.GetFullPath(args[1]), pdb = Path.GetFullPath(args[2]);
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[3]));
            Require(!Directory.Exists(output) && !File.Exists(output), "NEWOUT already exists");
            Require(Directory.Exists(root), "Producer root missing");
            Require(Path.GetFileName(dll) == "PresentationCore.dll", "Unexpected module filename");
            var inventoryBytes = File.ReadAllBytes(args[4]);
            using var inventory = JsonDocument.Parse(inventoryBytes);
            Require(inventory.RootElement.GetProperty("assembly").GetString() == "PresentationCore" && inventory.RootElement.GetProperty("type").GetString() == Target, "Wrong inventory identity");
            var names = inventory.RootElement.GetProperty("methods").EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            var expectedNames = names.ToHashSet(StringComparer.Ordinal);
            Require(names.Length == 142 && expectedNames.Count == 142 && expectedNames.Contains(".ctor") && names.Count(n => n.StartsWith("get_", StringComparison.Ordinal)) == 141, "Expected exact 142-name inventory");
            var dllBytes = File.ReadAllBytes(dll); var pdbBytes = File.ReadAllBytes(pdb);
            using var pe = new PEReader(new MemoryStream(dllBytes, false));
            using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes, false));
            var md = pe.GetMetadataReader(); var pd = provider.GetMetadataReader();
            Require(md.GetString(md.GetAssemblyDefinition().Name) == "PresentationCore", "Unexpected assembly identity");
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
            var targets = md.TypeDefinitions.Where(h => TypeName(h) == Target).ToArray();
            Require(targets.Length == 1, "Expected exactly one Colors definition");
            var target = md.GetTypeDefinition(targets[0]);
            Require((target.Attributes & TypeAttributes.Sealed) != 0 && (target.Attributes & TypeAttributes.Abstract) == 0, "Expected sealed nonstatic Colors");
            var handles = target.GetMethods().ToArray();
            Require(handles.Length == 142, "Expected exactly 142 declared methods");
            var actualNames = handles.Select(h => md.GetString(md.GetMethodDefinition(h).Name)).ToArray();
            Require(actualNames.Distinct(StringComparer.Ordinal).Count() == 142 && expectedNames.SetEquals(actualNames), "Declared method names differ from inventory");
            var ranges = new SortedDictionary<string, List<Interval>>(StringComparer.Ordinal);
            var sources = new SortedDictionary<string, object>(StringComparer.Ordinal);
            var methods = new List<object>();
            var signatures = new SignatureNames();
            foreach (var mh in handles)
            {
                var method = md.GetMethodDefinition(mh); string name = md.GetString(method.Name);
                var signature = method.DecodeSignature(signatures, (object?)null);
                bool ctor = name == ".ctor";
                Require(signature.GenericParameterCount == 0 && signature.ParameterTypes.Length == 0 && method.GetGenericParameters().Count == 0, "Expected nongeneric no-argument method: " + name);
                Require(signature.Header.CallingConvention == SignatureCallingConvention.Default, "Unexpected calling convention: " + name);
                Require((method.Attributes & (MethodAttributes.Abstract | MethodAttributes.PinvokeImpl)) == 0 && (method.ImplAttributes & (MethodImplAttributes.CodeTypeMask | MethodImplAttributes.ManagedMask)) == MethodImplAttributes.IL, "Expected managed IL method: " + name);
                Require((method.Attributes & MethodAttributes.SpecialName) != 0, "Expected special name: " + name);
                if (ctor)
                    Require((method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Private && (method.Attributes & MethodAttributes.Static) == 0 && (method.Attributes & MethodAttributes.RTSpecialName) != 0 && signature.Header.IsInstance && signature.ReturnType == "Void", "Wrong private constructor shape");
                else
                    Require((method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public && (method.Attributes & MethodAttributes.Static) != 0 && !signature.Header.IsInstance && signature.ReturnType == "valuetype:System.Windows.Media.Color", "Wrong public static Color getter shape: " + name);
                Require(method.RelativeVirtualAddress != 0, "Selected method lacks RVA: " + name);
                var body = pe.GetMethodBody(method.RelativeVirtualAddress);
                var il = body.GetILBytes() ?? throw new InvalidDataException("Unreadable IL: " + name);
                Require(il.Length > 0, "Empty IL: " + name);
                var debug = pd.GetMethodDebugInformation(mh.ToDebugInformationHandle());
                var points = new List<object>(); int visible = 0, previousOffset = -1;
                foreach (var point in debug.GetSequencePoints())
                {
                    Require(point.Offset >= previousOffset && point.Offset >= 0 && point.Offset < il.Length, "Invalid sequence point IL offset");
                    previousOffset = point.Offset;
                    if (point.IsHidden) { points.Add(new { offset = point.Offset, hidden = true }); continue; }
                    var dh = point.Document.IsNil ? debug.Document : point.Document;
                    Require(!dh.IsNil, "Visible point has nil document");
                    var documentRecord = pd.GetDocument(dh);
                    string document = pd.GetString(documentRecord.Name);
                    Require(Path.IsPathFullyQualified(document), "Source document must be absolute: " + document);
                    string absolute = Path.GetFullPath(document);
                    Require(absolute.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Source outside producer root: " + document);
                    string relative = Path.GetRelativePath(root, absolute).Replace('\\', '/');
                    Require(!documentRecord.HashAlgorithm.IsNil && pd.GetGuid(documentRecord.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16"), "Document checksum must be SHA256: " + document);
                    var sourceBytes = File.ReadAllBytes(absolute); var sourceHash = SHA256.HashData(sourceBytes);
                    Require(sourceHash.AsSpan().SequenceEqual(pd.GetBlobBytes(documentRecord.Hash)), "Source checksum mismatch: " + document);
                    sources[relative] = new { document, path = relative, sha256 = Convert.ToHexString(sourceHash), pdbDocumentToken = MetadataTokens.GetToken(dh), checksumAlgorithm = "SHA256" };
                    Require(point.StartLine > 0 && point.EndLine >= point.StartLine, "Invalid source interval");
                    if (!ranges.TryGetValue(relative, out var list)) ranges.Add(relative, list = []);
                    list.Add(new Interval(point.StartLine, point.EndLine)); visible++;
                    points.Add(new { offset = point.Offset, hidden = false, document, path = relative, startLine = point.StartLine, endLine = point.EndLine, startColumn = point.StartColumn, endColumn = point.EndColumn });
                }
                Require(visible > 0, "Selected method has no visible source points: " + name);
                methods.Add(new { declaringType = Target, name, token = "0x" + MetadataTokens.GetToken(mh).ToString("X8"), rva = method.RelativeVirtualAddress, attributes = method.Attributes.ToString(), returnType = signature.ReturnType, ilLength = il.Length, ilSha256 = Hash(il), maxStack = body.MaxStack, localSignatureToken = MetadataTokens.GetToken(body.LocalSignature), exceptionRegionCount = body.ExceptionRegions.Length, sequencePoints = points });
            }
            var files = ranges.Select(pair =>
            {
                var merged = new List<Interval>();
                foreach (var range in pair.Value.OrderBy(r => r.Start).ThenBy(r => r.End))
                {
                    if (merged.Count > 0 && (long)range.Start <= (long)merged[^1].End + 1) merged[^1] = new Interval(merged[^1].Start, Math.Max(merged[^1].End, range.End));
                    else merged.Add(range);
                }
                return new { path = pair.Key, ranges = merged.Select(r => new { start = r.Start, end = r.End }).ToArray() };
            }).ToArray();
            var options = new JsonSerializerOptions { WriteIndented = true };
            string receipt = JsonSerializer.Serialize(new { scopeValidated = true, coverageMeasured = false, dll, pdb, originalProducerRoot = root, moduleSha256 = Hash(dllBytes), pdbSha256 = Hash(pdbBytes), inventorySha256 = Hash(inventoryBytes), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), pdbGuid = id.Guid, pdbStamp = id.Stamp, pdbAge = cv.Age, pdbChecksum = Convert.ToHexString(checksum), methodCount = methods.Count, methods, sources, files, caveat = "PE-selected complete 142 method bodies; all visible PDB sequence point intervals retained, including generated obj/g.cs documents where present. Hidden sequence points audited separately. Shared source ranges may also overlap excluded methods; range-only coverage cannot prove exclusive method execution. Scope validation is not coverage measurement. Branch denominator must come from actual coverage instrumentation; zero branches is zero, not a synthetic 100 percent." }, options);
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "changed-methods.json"), JsonSerializer.Serialize(new { files }, options));
            File.WriteAllText(Path.Combine(output, "receipt.json"), receipt);
            Console.WriteLine(receipt); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(JsonSerializer.Serialize(new { scopeValidated = false, error = error.Message, errorType = error.GetType().Name })); return 1; }
    }
    sealed class SignatureNames : ISignatureTypeProvider<string, object?>
    {
        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) { var t = reader.GetTypeDefinition(handle); return (rawTypeKind == 0x11 ? "valuetype:" : "class:") + reader.GetString(t.Namespace) + "." + reader.GetString(t.Name); }
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) { var t = reader.GetTypeReference(handle); return (rawTypeKind == 0x11 ? "valuetype:" : "class:") + reader.GetString(t.Namespace) + "." + reader.GetString(t.Name); }
        public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, context);
        public string GetArrayType(string element, ArrayShape shape) => element + "[array]";
        public string GetByReferenceType(string element) => element + "&";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "functionpointer";
        public string GetGenericInstantiation(string type, System.Collections.Immutable.ImmutableArray<string> arguments) => type + "<generic>";
        public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
        public string GetGenericTypeParameter(object? context, int index) => "!" + index;
        public string GetModifiedType(string modifier, string type, bool required) => "modified:" + type;
        public string GetPinnedType(string element) => "pinned:" + element;
        public string GetPointerType(string element) => element + "*";
        public string GetSZArrayType(string element) => element + "[]";
    }
}
