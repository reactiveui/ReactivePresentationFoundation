using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length == 3 && args[0] == "--write-executable-control")
{
    using var controlActor = new Actor(args[1]);
    controlActor.WriteExecutableControl(args[1], args[2]);
    return 0;
}

if (args.Length != 3)
{
    throw new ArgumentException("Use <actual-before-PresentationCore.dll> <actual-after-PresentationCore.dll> <new-report.json>. No Microsoft reference or genuine runtime assembly is an input.");
}

using var before = new Actor(args[0]);
using var after = new Actor(args[1]);
var differences = new List<string>();
if (before.AssemblyIdentity != after.AssemblyIdentity)
{
    differences.Add("Physical producer assembly identity changed.");
}

var oldMethods = before.Methods();
var newMethods = after.Methods();
var rawIdentical = 0;
var semanticIdentical = 0;
var renamedParameters = 0;
var approvedReturnRowsRemoved = 0;
var expectedRenames = new Dictionary<string, (int Sequence, string Before, string After)>(StringComparer.Ordinal)
{
    ["System.IFormattable.ToString"] = (2, "formatProvider", "provider"),
};
foreach (var (key, original) in oldMethods)
{
    if (!newMethods.TryGetValue(key, out var candidate))
    {
        differences.Add(key + ": method missing or signature/owner changed.");
        continue;
    }

    if (original.Header != candidate.Header || !original.Instructions.SequenceEqual(candidate.Instructions) || !original.Exceptions.SequenceEqual(candidate.Exceptions))
    {
        differences.Add(key + ": executable body, locals, exception regions, or method flags changed.");
    }
    else
    {
        semanticIdentical++;
    }

    if (original.Code.SequenceEqual(candidate.Code))
    {
        rawIdentical++;
    }

    // Only these two exact members may lose a NullableAttribute(1)-only return
    // Param row. The private Format helper also has NullableContext(2) before
    // repair. These metadata transitions are separate from executable proof.
    const string privateFormatSignature = "(header=32;generic=0;required=2;primitive:String,kind=18:[System.Runtime,Version=10.0.0.0,Culture=,Key=B03F5F7F11D50A3A,Flags=0]System.IFormatProvider)->primitive:String";
    var approvedPrivateFormat = original.Name == "Format"
        && original.Signature == privateFormatSignature
        && candidate.Signature == privateFormatSignature
        && (original.MethodAttributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Private
        && (candidate.MethodAttributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Private
        && (original.MethodAttributes & MethodAttributes.Static) == 0
        && (candidate.MethodAttributes & MethodAttributes.Static) == 0;
    var approvedReturnRowRemoval = original.Owner == Actor.Parent
        && (original.Name == "System.IFormattable.ToString" || approvedPrivateFormat)
        && original.Parameters.TryGetValue(0, out var returnRow)
        && returnRow.Name.Length == 0
        && returnRow.Attributes == ParameterAttributes.None
        && returnRow.Default == "none"
        && returnRow.SoleNullableOneAttribute
        && !candidate.Parameters.ContainsKey(0)
        && original.Parameters.Count == 3
        && candidate.Parameters.Count == 2;
    if (approvedReturnRowRemoval)
    {
        approvedReturnRowsRemoved++;
    }

    if (original.Parameters.Count != candidate.Parameters.Count + (approvedReturnRowRemoval ? 1 : 0))
    {
        differences.Add(key + ": parameter row count changed.");
        continue;
    }

    foreach (var (sequence, parameter) in original.Parameters)
    {
        if (sequence == 0 && approvedReturnRowRemoval)
        {
            continue;
        }

        if (!candidate.Parameters.TryGetValue(sequence, out var next) || parameter.Attributes != next.Attributes || parameter.Default != next.Default)
        {
            differences.Add(key + ": parameter flags/default or sequence changed at " + sequence);
            continue;
        }

        if (original.Owner == Actor.Parent && expectedRenames.TryGetValue(original.Name, out var rename) && sequence == rename.Sequence)
        {
            if (parameter.Name != rename.Before || next.Name != rename.After)
            {
                differences.Add(key + ": required parameter rename missing at " + sequence);
            }
            else
            {
                renamedParameters++;
            }
        }
        else if (parameter.Name != next.Name)
        {
            differences.Add(key + ": unapproved parameter rename at " + sequence);
        }
    }
}

foreach (var added in newMethods.Keys.Except(oldMethods.Keys))
{
    differences.Add(added + ": method added.");
}

if (renamedParameters != 1)
{
    differences.Add("Expected exactly one approved provider parameter rename; observed " + renamedParameters);
}

if (approvedReturnRowsRemoved != 2)
{
    differences.Add("Expected exactly two approved NullableAttribute(1)-only return Param row removals; observed " + approvedReturnRowsRemoved);
}

if (oldMethods.Count != 52 || newMethods.Count != 52 || rawIdentical != 52 || semanticIdentical != 52)
{
    differences.Add("Expected exactly 52 before/after methods with 52 raw IL-byte and semantic-body matches.");
}

var passed = differences.Count == 0;
using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(output, new
{
    passed,
    before = new { path = Path.GetFullPath(args[0]), sha256 = before.Sha256, owner = before.AssemblyIdentity },
    after = new { path = Path.GetFullPath(args[1]), sha256 = after.Sha256, owner = after.AssemblyIdentity },
    methodsBefore = oldMethods.Count,
    methodsAfter = newMethods.Count,
    rawCodeByteIdenticalMethods = rawIdentical,
    semanticBodyIdenticalMethods = semanticIdentical,
    approvedParameterRenames = renamedParameters,
    approvedNullableOnlyReturnRowsRemoved = approvedReturnRowsRemoved,
    differences,
    scope = "All declared methods (public/protected/private/explicit/static/constructors) on the actual Int32Collection parent and every nested type. Method mapping ignores only parameter names and metadata row numbers. Exact IL opcode/non-token operand bytes, semantic token identities, max stack, InitLocals, decoded local signatures and every exception-region field are compared. Physical assembly identities, including version/culture/key/flags, are never normalized. No Microsoft IL is read. Attributes/PDBs and unrelated product types are outside this body proof; strict V309 owns canonical metadata acceptance.",
}, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine(passed ? "PASS: all 52 actual method bodies and raw IL bytes preserved; exactly one provider parameter rename and two NullableAttribute(1)-only return Param row removals." : "FAIL: actual body/parameter proof failed; inspect report.");
return passed ? 0 : 1;

internal sealed class Actor : IDisposable, ISignatureTypeProvider<string, object?>
{
    internal const string Parent = "System.Windows.Media.Int32Collection";
    private readonly FileStream _stream;
    private readonly PEReader _pe;
    private readonly MetadataReader _reader;
    private static readonly Dictionary<ushort, OpCode> Opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => unchecked((ushort)o.Value));

    internal Actor(string path)
    {
        _stream = File.OpenRead(path);
        Sha256 = Convert.ToHexString(SHA256.HashData(_stream)).ToLowerInvariant();
        _stream.Position = 0;
        _pe = new PEReader(_stream);
        _reader = _pe.GetMetadataReader();
        var definition = _reader.GetAssemblyDefinition();
        if (_reader.GetString(definition.Name) != "PresentationCore")
        {
            throw new InvalidDataException("An actual PresentationCore producer is required.");
        }

        AssemblyIdentity = Assembly(definition.Name, definition.Version, definition.Culture, definition.PublicKey, definition.Flags);
        // Own-source markers reject the canonical Microsoft actor without loading or reading its IL.
        var parent = _reader.TypeDefinitions.Single(h => TypeName(h) == Parent);
        var type = _reader.GetTypeDefinition(parent);
        var fields = type.GetFields().Select(h => _reader.GetString(_reader.GetFieldDefinition(h).Name)).ToArray();
        if (!fields.Contains("_items") || !fields.Contains("_version") || !type.GetMethods().Any(h => _reader.GetString(_reader.GetMethodDefinition(h).Name) == "CopyItems"))
        {
            throw new InvalidDataException("Only the actual RPF Int32Collection producer is accepted; own-source markers absent.");
        }
    }

    internal string Sha256 { get; }
    internal string AssemblyIdentity { get; }

    internal void WriteExecutableControl(string input, string output)
    {
        // This is a disposable, deliberately changed actual binary, never a product source edit.
        // Enumerator's initial position changes from -1 to 0, so enumeration skips the first item.
        var owner = _reader.TypeDefinitions.Single(h => TypeName(h) == Parent + "+Enumerator");
        var handle = _reader.GetTypeDefinition(owner).GetMethods().Single(h => _reader.GetString(_reader.GetMethodDefinition(h).Name) == ".ctor");
        var method = _reader.GetMethodDefinition(handle);
        var code = _pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes() ?? throw new InvalidDataException("No control IL.");
        var offset = int.Parse(Decode(code).Single(i => i.Split(':')[1] == "0015").Split(':')[0], System.Globalization.CultureInfo.InvariantCulture);
        var section = _pe.PEHeaders.SectionHeaders.Single(s => method.RelativeVirtualAddress >= s.VirtualAddress && method.RelativeVirtualAddress < s.VirtualAddress + Math.Max(s.VirtualSize, s.SizeOfRawData));
        var file = File.ReadAllBytes(input);
        var bodyStart = checked(section.PointerToRawData + method.RelativeVirtualAddress - section.VirtualAddress);
        var headerSize = (file[bodyStart] & 3) switch
        {
            2 => 1,
            3 => (file[bodyStart + 1] >> 4) * 4,
            _ => throw new InvalidDataException("Unknown method body header."),
        };
        var codeStart = checked(bodyStart + headerSize);
        if (!file.AsSpan(codeStart, code.Length).SequenceEqual(code) || file[codeStart + offset] != 0x15)
        {
            throw new InvalidDataException("Control file/IL mapping mismatch.");
        }

        file[codeStart + offset] = 0x16; // ldc.i4.m1 -> ldc.i4.0, same size and valid IL.
        using var destination = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        destination.Write(file);
        Console.WriteLine("Wrote disposable executable negative control: Enumerator .ctor initial index -1 -> 0. Never execute or promote this binary.");
    }

    internal Dictionary<string, Body> Methods()
    {
        var result = new Dictionary<string, Body>(StringComparer.Ordinal);
        var owners = new HashSet<string>(StringComparer.Ordinal);
        foreach (var typeHandle in _reader.TypeDefinitions)
        {
            var owner = TypeName(typeHandle);
            if (owner != Parent && !owner.StartsWith(Parent + "+", StringComparison.Ordinal))
            {
                continue;
            }

            owners.Add(owner);
            foreach (var methodHandle in _reader.GetTypeDefinition(typeHandle).GetMethods())
            {
                var method = _reader.GetMethodDefinition(methodHandle);
                var name = _reader.GetString(method.Name);
                var key = Token(methodHandle);
                var header = $"{method.Attributes}|{method.ImplAttributes}|body={method.RelativeVirtualAddress != 0}";
                var code = Array.Empty<byte>();
                var instructions = new List<string>();
                var exceptions = new List<string>();
                if (method.RelativeVirtualAddress != 0)
                {
                    var body = _pe.GetMethodBody(method.RelativeVirtualAddress);
                    header += $"|maxstack={body.MaxStack}|initlocals={body.LocalVariablesInitialized}|locals={Locals(body.LocalSignature)}";
                    code = body.GetILBytes() ?? throw new InvalidDataException("Missing method IL.");
                    instructions = Decode(code);
                    exceptions.AddRange(body.ExceptionRegions.Select(r => $"{r.Kind}|{r.TryOffset}|{r.TryLength}|{r.HandlerOffset}|{r.HandlerLength}|filter={r.FilterOffset}|catch={Token(r.CatchType)}"));
                }

                var parameters = new Dictionary<int, ParameterRow>();
                foreach (var handle in method.GetParameters())
                {
                    var parameter = _reader.GetParameter(handle);
                    var constant = parameter.GetDefaultValue();
                    var defaultValue = constant.IsNil ? "none" : Constant(constant);
                    parameters.Add(parameter.SequenceNumber, new(_reader.GetString(parameter.Name), parameter.Attributes, defaultValue, SoleNullableOneAttribute(parameter)));
                }

                result.Add(key, new(owner, name, Signature(method.DecodeSignature(this, null)), method.Attributes, header, code, instructions, exceptions, parameters));
            }
        }

        if (!owners.SetEquals(new[] { Parent, Parent + "+Enumerator" }))
        {
            throw new InvalidDataException("Expected exactly the parent and Enumerator nested owners.");
        }

        return result;
    }

    private string Constant(ConstantHandle handle)
    {
        var constant = _reader.GetConstant(handle);
        return constant.TypeCode + ":" + Convert.ToHexString(_reader.GetBlobBytes(constant.Value));
    }

    private bool SoleNullableOneAttribute(Parameter parameter)
    {
        var handles = parameter.GetCustomAttributes();
        if (handles.Count != 1)
        {
            return false;
        }

        var attribute = _reader.GetCustomAttribute(handles.Single());
        const string expectedConstructor = "[System.Runtime,Version=10.0.0.0,Culture=,Key=B03F5F7F11D50A3A,Flags=0]System.Runtime.CompilerServices.NullableAttribute::.ctor(header=32;generic=0;required=1;primitive:Byte)->primitive:Void";
        return Token(attribute.Constructor) == expectedConstructor
            && Convert.ToHexString(_reader.GetBlobBytes(attribute.Value)) == "0100010000";
    }

    private List<string> Decode(byte[] code)
    {
        var instructions = new List<string>();
        var offset = 0;
        while (offset < code.Length)
        {
            var start = offset;
            ushort value = code[offset++];
            if (value == 0xfe)
            {
                value = (ushort)(0xfe00 | code[offset++]);
            }

            if (!Opcodes.TryGetValue(value, out var opcode))
            {
                throw new InvalidDataException("Unrecognized opcode.");
            }

            var length = opcode.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI or OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString or OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => checked(4 + (4 * BitConverter.ToInt32(code, offset))),
                _ => throw new InvalidDataException("Unsupported operand kind: " + opcode.OperandType),
            };
            if (length < 0 || length > code.Length - offset)
            {
                throw new InvalidDataException("Malformed IL operand.");
            }

            var operand = opcode.OperandType switch
            {
                OperandType.InlineString => JsonSerializer.Serialize(_reader.GetUserString(MetadataTokens.UserStringHandle(BitConverter.ToInt32(code, offset) & 0xffffff))),
                OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineTok or OperandType.InlineType => Token(MetadataTokens.EntityHandle(BitConverter.ToInt32(code, offset))),
                _ => Convert.ToHexString(code.AsSpan(offset, length)),
            };
            instructions.Add($"{start}:{value:x4}:{operand}");
            offset += length;
        }

        return instructions;
    }

    private string Locals(StandaloneSignatureHandle handle) => handle.IsNil ? "none" : string.Join(";", _reader.GetStandaloneSignature(handle).DecodeLocalSignature(this, null));

    private string Token(EntityHandle handle)
    {
        if (handle.IsNil)
        {
            return "nil";
        }

        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
                return $"[{AssemblyIdentity}]{TypeName((TypeDefinitionHandle)handle)}";
            case HandleKind.TypeReference:
                return ReferenceName((TypeReferenceHandle)handle);
            case HandleKind.TypeSpecification:
                return _reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(this, null);
            case HandleKind.MethodDefinition:
                var method = _reader.GetMethodDefinition((MethodDefinitionHandle)handle);
                return Token(method.GetDeclaringType()) + "::" + _reader.GetString(method.Name) + Signature(method.DecodeSignature(this, null));
            case HandleKind.FieldDefinition:
                var field = _reader.GetFieldDefinition((FieldDefinitionHandle)handle);
                return Token(field.GetDeclaringType()) + "::" + _reader.GetString(field.Name) + ":" + field.DecodeSignature(this, null);
            case HandleKind.MemberReference:
                var member = _reader.GetMemberReference((MemberReferenceHandle)handle);
                return Token(member.Parent) + "::" + _reader.GetString(member.Name) + (member.GetKind() == MemberReferenceKind.Method ? Signature(member.DecodeMethodSignature(this, null)) : ":" + member.DecodeFieldSignature(this, null));
            case HandleKind.MethodSpecification:
                var specification = _reader.GetMethodSpecification((MethodSpecificationHandle)handle);
                return Token(specification.Method) + "<" + string.Join(",", specification.DecodeSignature(this, null)) + ">";
            case HandleKind.StandaloneSignature:
                return "calli" + Signature(_reader.GetStandaloneSignature((StandaloneSignatureHandle)handle).DecodeMethodSignature(this, null));
            case HandleKind.ModuleReference:
                return $"[{AssemblyIdentity}]module:" + _reader.GetString(_reader.GetModuleReference((ModuleReferenceHandle)handle).Name);
            default:
                throw new InvalidDataException("Unsupported metadata token kind: " + handle.Kind);
        }
    }

    private string TypeName(TypeDefinitionHandle handle)
    {
        var type = _reader.GetTypeDefinition(handle);
        var parent = type.GetDeclaringType();
        return parent.IsNil ? _reader.GetString(type.Namespace) + "." + _reader.GetString(type.Name) : TypeName(parent) + "+" + _reader.GetString(type.Name);
    }

    private string ReferenceName(TypeReferenceHandle handle)
    {
        var type = _reader.GetTypeReference(handle);
        var name = _reader.GetString(type.Name);
        if (type.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            return ReferenceName((TypeReferenceHandle)type.ResolutionScope) + "+" + name;
        }

        var scope = type.ResolutionScope.Kind switch
        {
            HandleKind.AssemblyReference => ReferenceAssembly((AssemblyReferenceHandle)type.ResolutionScope),
            HandleKind.ModuleDefinition => AssemblyIdentity,
            HandleKind.ModuleReference => Token((ModuleReferenceHandle)type.ResolutionScope),
            _ => throw new InvalidDataException("Unsupported physical type scope: " + type.ResolutionScope.Kind),
        };
        return $"[{scope}]{_reader.GetString(type.Namespace)}.{name}";
    }

    private string ReferenceAssembly(AssemblyReferenceHandle handle)
    {
        var assembly = _reader.GetAssemblyReference(handle);
        return Assembly(assembly.Name, assembly.Version, assembly.Culture, assembly.PublicKeyOrToken, assembly.Flags);
    }

    private string Assembly(StringHandle name, Version version, StringHandle culture, BlobHandle key, AssemblyFlags flags)
        => $"{_reader.GetString(name)},Version={version},Culture={_reader.GetString(culture)},Key={Convert.ToHexString(_reader.GetBlobBytes(key))},Flags={(int)flags}";

    private static string Signature(MethodSignature<string> signature)
        => $"(header={signature.Header.RawValue};generic={signature.GenericParameterCount};required={signature.RequiredParameterCount};{string.Join(",", signature.ParameterTypes)})->{signature.ReturnType}";

    public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[rank={shape.Rank};sizes={string.Join(",", shape.Sizes)};bounds={string.Join(",", shape.LowerBounds)}]";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr" + Signature(signature);
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => $"mod({isRequired},{modifier}){unmodifiedType}";
    public string GetPinnedType(string elementType) => "pinned " + elementType;
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => "primitive:" + typeCode;
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => $"kind={rawTypeKind}:" + Token(handle);
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => $"kind={rawTypeKind}:" + Token(handle);
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => $"kind={rawTypeKind}:" + Token(handle);

    public void Dispose()
    {
        _pe.Dispose();
        _stream.Dispose();
    }
}

internal sealed record ParameterRow(string Name, ParameterAttributes Attributes, string Default, bool SoleNullableOneAttribute);
internal sealed record Body(string Owner, string Name, string Signature, MethodAttributes MethodAttributes, string Header, byte[] Code, List<string> Instructions, List<string> Exceptions, Dictionary<int, ParameterRow> Parameters);
