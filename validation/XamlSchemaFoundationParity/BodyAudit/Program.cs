using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3)
    throw new ArgumentException("Usage: BodyAudit <own DLL> <matching portable PDB> <output JSON>");
var dllPath = Path.GetFullPath(args[0]);
var pdbPath = Path.GetFullPath(args[1]);
using var dllStream = File.OpenRead(dllPath);
using var pe = new PEReader(dllStream);
var md = pe.GetMetadataReader();
using var pdbStream = File.OpenRead(pdbPath);
using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
var pdb = provider.GetMetadataReader();
var pdbId = pdb.DebugMetadataHeader!.Id.ToArray();
var pdbGuid = new Guid(pdbId.AsSpan(0, 16));
var pdbStamp = BinaryPrimitives.ReadUInt32LittleEndian(pdbId.AsSpan(16, 4));
var codeViews = pe.ReadDebugDirectory().Where(e => e.Type == DebugDirectoryEntryType.CodeView).Select(e =>
{
    var cv = pe.ReadCodeViewDebugDirectoryData(e);
    return new { cv.Path, cv.Guid, cv.Age, Stamp = e.Stamp, Matches = cv.Guid == pdbGuid && e.Stamp == pdbStamp && cv.Age == 1 };
}).ToArray();
if (codeViews.Length != 1 || !codeViews[0].Matches)
    throw new InvalidDataException("PE CodeView GUID/stamp/age does not match portable PDB identity.");
string Document(DocumentHandle h) => h.IsNil ? "" : pdb.GetString(pdb.GetDocument(h).Name);
string TypeName(TypeDefinitionHandle h)
{
    var t = md.GetTypeDefinition(h);
    return md.GetString(t.Namespace) + "." + md.GetString(t.Name);
}
var targets = new Dictionary<string, string>
{
    ["System.Xaml.IXamlSchemaContextProvider"] = "IXamlSchemaContextProvider.cs",
    ["System.Xaml.Schema.AllowedMemberLocations"] = "AllowedMemberLocations.cs",
    ["System.Xaml.Schema.ShouldSerializeResult"] = "ShouldSerializeResult.cs",
    ["System.Xaml.Schema.XamlCollectionKind"] = "XamlCollectionKind.cs",
    ["System.Windows.Markup.MemberDefinition"] = "MemberDefinition.cs",
};
var methods = md.MethodDefinitions.Select(h =>
{
    var m = md.GetMethodDefinition(h);
    var debug = pdb.GetMethodDebugInformation(h.ToDebugInformationHandle());
    var points = debug.GetSequencePoints().Select(p => new
    {
        p.Offset, p.IsHidden, p.StartLine, p.StartColumn, p.EndLine, p.EndColumn,
        Document = Document(p.Document.IsNil ? debug.Document : p.Document),
    }).ToArray();
    var body = m.RelativeVirtualAddress == 0 ? null : pe.GetMethodBody(m.RelativeVirtualAddress);
    var il = body?.GetILBytes();
    string? calledMember = null;
    bool baseCallOnly = false;
    // Release empty constructor: ldarg.0; call instance void System.Object::.ctor(); ret.
    // Decode only this exact own-product IL shape, resolving the operand in this own PE.
    if (il is { Length: 7 } && il[0] == 0x02 && il[1] == 0x28 && il[6] == 0x2a)
    {
        var operand = MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(2, 4)));
        if (operand.Kind == HandleKind.MemberReference)
        {
            var member = md.GetMemberReference((MemberReferenceHandle)operand);
            if (member.Parent.Kind == HandleKind.TypeReference)
            {
                var type = md.GetTypeReference((TypeReferenceHandle)member.Parent);
                calledMember = md.GetString(type.Namespace) + "." + md.GetString(type.Name) + "::" + md.GetString(member.Name);
                baseCallOnly = calledMember == "System.Object::.ctor" && Convert.ToHexString(md.GetBlobBytes(member.Signature)) == "200001";
            }
        }
    }
    return new
    {
        Token = "0x" + MetadataTokens.GetToken(h).ToString("X8"), Type = TypeName(m.GetDeclaringType()), Name = md.GetString(m.Name),
        Flags = m.Attributes.ToString(), FlagsHex = "0x" + ((int)m.Attributes).ToString("X4"),
        ImplementationFlags = m.ImplAttributes.ToString(), Rva = m.RelativeVirtualAddress,
        HasIlBody = body is not null, IlByteCount = il?.Length ?? 0, IlHex = il is null ? null : Convert.ToHexString(il),
        CalledMember = calledMember, BaseCallOnly = baseCallOnly,
        TotalSequencePoints = points.Length, VisibleSequencePoints = points.Count(p => !p.IsHidden), Points = points,
    };
}).ToArray();
var types = targets.Select(pair =>
{
    var handles = md.TypeDefinitions.Where(h => TypeName(h) == pair.Key).ToArray();
    if (handles.Length != 1) throw new InvalidDataException("Expected one type: " + pair.Key);
    var t = md.GetTypeDefinition(handles[0]);
    var ownMethods = methods.Where(m => m.Type == pair.Key).ToArray();
    // Also inspect every method in the module for points mapped to this file, so generated
    // helper methods outside the target type cannot silently escape the source-file scope.
    var fileMethods = methods.Where(m => m.Points.Any(p => Path.GetFileName(p.Document) == pair.Value)).ToArray();
    var visible = fileMethods.Sum(m => m.Points.Count(p => !p.IsHidden && Path.GetFileName(p.Document) == pair.Value));
    var sourceDocs = pdb.Documents.Select(h => Document(h)).Where(d => Path.GetFileName(d) == pair.Value).ToArray();
    var unmappedBodies = ownMethods.Where(m => m.HasIlBody && m.VisibleSequencePoints == 0).ToArray();
    var noUserBody = unmappedBodies.All(m => m.Name == ".ctor" && m.BaseCallOnly);
    var decision = visible > 0 ? "MUST_INCLUDE_WHOLE_FILE_IN_COVERAGE_GATE" :
        !noUserBody ? "REQUIRES_MANUAL_REVIEW_UNMAPPED_IL" :
        unmappedBodies.Length > 0 ? "N/A_COMPILER_SYNTHESIZED_BASE_ONLY_CONSTRUCTOR_NO_EXECUTABLE_SOURCE_LINES" : "N/A_DECLARATION_ONLY_NO_IL_BODIES_OR_EXECUTABLE_SOURCE_POINTS";
    return new { Type = pair.Key, SourceFile = pair.Value, TypeFlags = t.Attributes.ToString(), MethodDefCount = ownMethods.Length,
        TotalSequencePoints = ownMethods.Sum(m => m.TotalSequencePoints), VisibleSequencePoints = ownMethods.Sum(m => m.VisibleSequencePoints),
        SourceDocuments = sourceDocs, SourceFileVisibleSequencePoints = visible, Decision = decision, Methods = ownMethods, AllModuleMethodsMappedToSourceFile = fileMethods };
}).ToArray();
var report = new
{
    Scope = "Own-product PE and portable PDB only; independent declaration audit, not a coverage report or coverage percentage.",
    Dll = dllPath, DllSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dllPath))),
    Pdb = pdbPath, PdbSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(pdbPath))),
    Mvid = md.GetGuid(md.GetModuleDefinition().Mvid), PortablePdbId = Convert.ToHexString(pdbId), PdbGuid = pdbGuid, PdbStamp = pdbStamp,
    CodeView = codeViews, Types = types,
};
File.WriteAllText(args[2], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
foreach (var t in types) Console.WriteLine($"{t.Type}: methods={t.MethodDefCount}, points={t.TotalSequencePoints}, visible={t.VisibleSequencePoints}, file-visible={t.SourceFileVisibleSequencePoints}: {t.Decision}");
Console.WriteLine($"PE/PDB identity MATCH; MVID={report.Mvid}; DLL SHA256={report.DllSha256}; PDB SHA256={report.PdbSha256}");
if (types.Any(t => t.Decision == "REQUIRES_MANUAL_REVIEW_UNMAPPED_IL")) return 2;
return 0;
