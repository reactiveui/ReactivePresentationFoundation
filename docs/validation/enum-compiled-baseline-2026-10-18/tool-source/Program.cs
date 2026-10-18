using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 4) throw new ArgumentException("Usage: Inventory genuineREFdir candidate-manifest.tsv manifestSHA256 output.json");
string refDir = Path.GetFullPath(args[0]), manifestPath = Path.GetFullPath(args[1]), outputPath = Path.GetFullPath(args[3]);
var inputs = new List<Input>();
Input Read(string path, string? expected = null)
{
    path = Path.GetFullPath(path);
    byte[] bytes = File.ReadAllBytes(path);
    string hash = Convert.ToHexString(SHA256.HashData(bytes));
    if (expected is not null && !hash.Equals(expected, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException($"SHA256 mismatch: {path}");
    var input = new Input(path, hash, bytes); inputs.Add(input); return input;
}
string[] Snapshot() => Directory.GetFiles(refDir, "*", SearchOption.TopDirectoryOnly).Select(Path.GetFullPath).Order(StringComparer.Ordinal).ToArray();
var manifest = Read(manifestPath, args[2]);
var owners = new Dictionary<string, Input?>(StringComparer.Ordinal);
foreach (string line in System.Text.Encoding.UTF8.GetString(manifest.Bytes).TrimStart('\uFEFF').Split('\n'))
{
    string row = line.TrimEnd('\r');
    if (string.IsNullOrWhiteSpace(row) || row.StartsWith('#')) continue;
    string[] cells = row.Split('\t');
    if (cells.SequenceEqual(new[] { "ownerName", "path", "sha256" })) continue;
    if (cells.Length != 3 || string.IsNullOrWhiteSpace(cells[0])) throw new InvalidDataException("Manifest rows must be ownerName<TAB>path<TAB>sha256");
    if ((cells[1].Length == 0) != (cells[2].Length == 0)) throw new InvalidDataException("Missing owners require both path and sha256 empty");
    if (cells[1].Length != 0 && (!Path.IsPathFullyQualified(cells[1]) || cells[2].Length != 64)) throw new InvalidDataException("Candidate path must be absolute with a 64-character SHA256");
    if (!owners.TryAdd(cells[0], cells[1].Length == 0 ? null : Read(cells[1], cells[2]))) throw new InvalidDataException($"Duplicate manifest owner: {cells[0]}");
}
string[] genuineSnapshot = Snapshot();
if (genuineSnapshot.Length == 0) throw new InvalidDataException("Genuine REF directory is empty");
if (Path.GetDirectoryName(outputPath) == refDir || inputs.Any(x => x.Path == outputPath)) throw new InvalidDataException("Output must not overwrite an input or reside in genuine REF directory");
var genuine = new List<AssemblyData>();
foreach (string path in genuineSnapshot)
{
    var input = Read(path);
    if (Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase)) genuine.Add(Inspect(input));
}
if (genuine.Count == 0) throw new InvalidDataException("No genuine DLL metadata inputs");
var candidate = new List<AssemblyData>();
foreach (var pair in owners)
{
    if (pair.Value is null) continue;
    var data = Inspect(pair.Value);
    if (data.Owner != pair.Key) throw new InvalidDataException($"Manifest owner {pair.Key} differs from metadata owner {data.Owner}");
    candidate.Add(data);
}
var outsideScope = genuine.Where(a => !owners.ContainsKey(a.Owner)).ToArray();
var genuineEnums = genuine.Where(a => owners.ContainsKey(a.Owner)).SelectMany(a => a.Types.Where(t => t.IsEnum && t.Visibility == "Public")).ToArray();
var candidateTypes = candidate.SelectMany(a => a.Types).ToArray();
var missing = genuineEnums.Where(g => !candidateTypes.Any(c => c.IsEnum && c.Visibility == "Public" && c.Owner == g.Owner && c.FullName == g.FullName)).Select(g => new
{
    Genuine = g, GenuineOwnerExistsInCandidate = candidate.Any(c => c.Owner == g.Owner),
    GenuineOwnerExplicitlyListed = owners.ContainsKey(g.Owner),
    MissingEverywhere = !candidateTypes.Any(c => c.IsEnum && c.Visibility == "Public" && c.FullName == g.FullName),
    SameNameCandidateDefinitions = candidateTypes.Where(c => c.FullName == g.FullName).ToArray()
}).ToArray();
var wrongOwner = genuineEnums.Select(g => new { g.Owner, g.FullName, CandidateDefinitions = candidateTypes.Where(c => c.FullName == g.FullName && c.Owner != g.Owner).ToArray() }).Where(x => x.CandidateDefinitions.Length != 0).ToArray();
var duplicates = candidateTypes.GroupBy(t => t.FullName, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => new { FullName = g.Key, Definitions = g.ToArray() }).ToArray();
var result = new
{
    Schema = "missing-enum-metadata-inventory-v3234", Scope = "Top-directory genuine files; DLL metadata only; candidate manifest owners define deficit scope; metadata/source absence is not runtime evidence",
    GenuineDirectory = refDir, Manifest = new { manifest.Path, manifest.Sha256 },
    CandidateOwners = owners.Select(x => new { Owner = x.Key, HasInput = x.Value is not null }).ToArray(),
    Inputs = inputs.Select(x => new { x.Path, x.Sha256, Length = x.Bytes.Length }).ToArray(),
    Genuine = genuine, Candidate = candidate, MissingFromExpectedOwner = missing, WrongOwnerDefinitions = wrongOwner, DuplicateCandidateDefinitions = duplicates,
    OutsideScopeGenuineOwners = outsideScope.Select(a => new { a.Owner, PublicTopLevelEnumCount = a.Types.Count(t => t.IsEnum && t.Visibility == "Public") }).ToArray(),
    NestedPublicGenuineEnums = genuine.SelectMany(a => a.Types.Where(t => t.IsEnum && t.Visibility == "NestedPublic")).ToArray(),
    NestedPublicCandidateEnums = candidateTypes.Where(t => t.IsEnum && t.Visibility == "NestedPublic").ToArray(),
    Summary = new { InScopeGenuinePublicTopLevelEnums = genuineEnums.Length, OutsideScopeGenuineOwnerCount = outsideScope.Length, OutsideScopeGenuinePublicTopLevelEnums = outsideScope.Sum(a => a.Types.Count(t => t.IsEnum && t.Visibility == "Public")), MissingFromExpectedOwner = missing.Length, MissingEverywhere = missing.Count(x => x.MissingEverywhere), WrongOwnerNames = wrongOwner.Length, DuplicateCandidateNames = duplicates.Length }
};
byte[] output = JsonSerializer.SerializeToUtf8Bytes(result, new JsonSerializerOptions { WriteIndented = true });
if (!Snapshot().SequenceEqual(genuineSnapshot, StringComparer.Ordinal)) throw new IOException("Genuine directory membership changed");
foreach (var input in inputs)
    if (!Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(input.Path))).Equals(input.Sha256, StringComparison.Ordinal)) throw new IOException($"Input changed: {input.Path}");
if (!Snapshot().SequenceEqual(genuineSnapshot, StringComparer.Ordinal)) throw new IOException("Genuine directory membership changed during final hash check");
using (var stream = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(output);

static AssemblyData Inspect(Input input)
{
    using var pe = new PEReader(new MemoryStream(input.Bytes, writable: false));
    if (!pe.HasMetadata) throw new InvalidDataException($"No CLI metadata: {input.Path}");
    MetadataReader r = pe.GetMetadataReader();
    if (!r.IsAssembly) throw new InvalidDataException($"Not an assembly: {input.Path}");
    var assembly = r.GetAssemblyDefinition(); string owner = r.GetString(assembly.Name);
    string TypeName(EntityHandle h) => h.IsNil ? "" : h.Kind switch
    {
        HandleKind.TypeReference => RefName((TypeReferenceHandle)h),
        HandleKind.TypeDefinition => DefName((TypeDefinitionHandle)h),
        HandleKind.TypeSpecification => "TypeSpec:" + Convert.ToHexString(r.GetBlobBytes(r.GetTypeSpecification((TypeSpecificationHandle)h).Signature)),
        _ => h.Kind.ToString()
    };
    string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    string RefName(TypeReferenceHandle h)
    {
        var t = r.GetTypeReference(h);
        return t.ResolutionScope.Kind == HandleKind.TypeReference ? RefName((TypeReferenceHandle)t.ResolutionScope) + "+" + r.GetString(t.Name) : Join(r.GetString(t.Namespace), r.GetString(t.Name));
    }
    string DefName(TypeDefinitionHandle h)
    {
        var t = r.GetTypeDefinition(h); var parent = t.GetDeclaringType();
        return parent.IsNil ? Join(r.GetString(t.Namespace), r.GetString(t.Name)) : DefName(parent) + "+" + r.GetString(t.Name);
    }
    AttributeData Attr(CustomAttributeHandle h)
    {
        var a = r.GetCustomAttribute(h); string name, sig;
        if (a.Constructor.Kind == HandleKind.MemberReference)
        {
            var ctor = r.GetMemberReference((MemberReferenceHandle)a.Constructor);
            name = TypeName(ctor.Parent) + "::" + r.GetString(ctor.Name); sig = Convert.ToHexString(r.GetBlobBytes(ctor.Signature));
        }
        else if (a.Constructor.Kind == HandleKind.MethodDefinition)
        {
            var ctor = r.GetMethodDefinition((MethodDefinitionHandle)a.Constructor);
            name = DefName(ctor.GetDeclaringType()) + "::" + r.GetString(ctor.Name); sig = Convert.ToHexString(r.GetBlobBytes(ctor.Signature));
        }
        else throw new InvalidDataException("Unexpected custom attribute constructor kind");
        return new(name, sig, Convert.ToHexString(r.GetBlobBytes(a.Value)));
    }
    FieldData Field(FieldDefinitionHandle h)
    {
        var f = r.GetFieldDefinition(h); var c = f.GetDefaultValue();
        string? code = null, raw = null; object? value = null;
        if (!c.IsNil)
        {
            var constant = r.GetConstant(c); byte[] b = r.GetBlobBytes(constant.Value); code = constant.TypeCode.ToString(); raw = Convert.ToHexString(b);
            value = constant.TypeCode switch
            {
                ConstantTypeCode.SByte => (sbyte)b[0], ConstantTypeCode.Byte => b[0],
                ConstantTypeCode.Int16 => BinaryPrimitives.ReadInt16LittleEndian(b), ConstantTypeCode.UInt16 => BinaryPrimitives.ReadUInt16LittleEndian(b),
                ConstantTypeCode.Int32 => BinaryPrimitives.ReadInt32LittleEndian(b), ConstantTypeCode.UInt32 => BinaryPrimitives.ReadUInt32LittleEndian(b),
                ConstantTypeCode.Int64 => BinaryPrimitives.ReadInt64LittleEndian(b), ConstantTypeCode.UInt64 => BinaryPrimitives.ReadUInt64LittleEndian(b),
                ConstantTypeCode.Char => (int)BinaryPrimitives.ReadUInt16LittleEndian(b), ConstantTypeCode.Boolean => b[0] != 0,
                _ => null
            };
        }
        return new(r.GetString(f.Name), (int)f.Attributes, f.Attributes.ToString(), Convert.ToHexString(r.GetBlobBytes(f.Signature)), code, raw, value);
    }
    var types = new List<TypeData>();
    foreach (var h in r.TypeDefinitions)
    {
        var t = r.GetTypeDefinition(h); var vis = t.Attributes & TypeAttributes.VisibilityMask;
        if ((vis == TypeAttributes.Public && !t.GetDeclaringType().IsNil) || (vis == TypeAttributes.NestedPublic && t.GetDeclaringType().IsNil)) throw new BadImageFormatException("Inconsistent type visibility/nesting");
        bool isEnum = TypeName(t.BaseType) == "System.Enum";
        if (vis != TypeAttributes.Public && vis != TypeAttributes.NestedPublic) continue;
        var fields = isEnum ? t.GetFields().Select(Field).ToArray() : Array.Empty<FieldData>();
        types.Add(new(owner, r.GetString(t.Namespace), r.GetString(t.Name), DefName(h), vis.ToString(), (int)t.Attributes, isEnum,
            TypeName(t.BaseType), fields, fields.Count(f => (f.Flags & (int)FieldAttributes.Literal) != 0), t.GetCustomAttributes().Select(Attr).ToArray()));
    }
    string ExportName(ExportedTypeHandle h)
    {
        var t = r.GetExportedType(h);
        return t.Implementation.Kind == HandleKind.ExportedType ? ExportName((ExportedTypeHandle)t.Implementation) + "+" + r.GetString(t.Name) : Join(r.GetString(t.Namespace), r.GetString(t.Name));
    }
    object Export(ExportedTypeHandle h)
    {
        var t = r.GetExportedType(h); string target = t.Implementation.Kind switch
        {
            HandleKind.AssemblyReference => r.GetString(r.GetAssemblyReference((AssemblyReferenceHandle)t.Implementation).Name),
            HandleKind.AssemblyFile => r.GetString(r.GetAssemblyFile((AssemblyFileHandle)t.Implementation).Name),
            HandleKind.ExportedType => ExportName((ExportedTypeHandle)t.Implementation), _ => t.Implementation.Kind.ToString()
        };
        return new { FullName = ExportName(h), Namespace = r.GetString(t.Namespace), Name = r.GetString(t.Name), Flags = (int)t.Attributes, FlagNames = t.Attributes.ToString(), t.IsForwarder, ImplementationKind = t.Implementation.Kind.ToString(), Target = target };
    }
    return new(owner, assembly.Version.ToString(), input.Path, input.Sha256, types.ToArray(), r.ExportedTypes.Select(Export).ToArray());
}
record Input(string Path, string Sha256, byte[] Bytes);
record AssemblyData(string Owner, string Version, string Path, string Sha256, TypeData[] Types, object[] ExportedTypes);
record TypeData(string Owner, string Namespace, string Name, string FullName, string Visibility, int Flags, bool IsEnum, string BaseType, FieldData[] Fields, int LiteralCount, AttributeData[] CustomAttributes);
record FieldData(string Name, int Flags, string FlagNames, string RawSignature, string? ConstantType, string? RawConstant, object? Value);
record AttributeData(string ConstructorName, string ConstructorSignature, string RawBlob);
