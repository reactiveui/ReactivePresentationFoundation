// SPDX-License-Identifier: MIT
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;

// Callable signature admission only. FullMetadata and body proofs are separate root gates.
internal sealed class Metadata : IDisposable, ISignatureTypeProvider<string, object?>
{
    internal static readonly IReadOnlyDictionary<string, string[]> Types = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["WindowsBase"] = ["System.Windows.Interop.MSG", "System.Windows.Interop.ThreadMessageEventHandler"],
        ["PresentationFramework"] = ["System.Windows.Controls.InitializingNewItemEventArgs", "System.Windows.Controls.InitializingNewItemEventHandler"]
    };
    private static readonly IReadOnlyDictionary<string, string[]> Members = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["System.Windows.Interop.MSG"] = ["get_hwnd", "set_hwnd", "get_message", "set_message", "get_wParam", "set_wParam", "get_lParam", "set_lParam", "get_time", "set_time", "get_pt_x", "set_pt_x", "get_pt_y", "set_pt_y"],
        ["System.Windows.Interop.ThreadMessageEventHandler"] = [".ctor", "Invoke"],
        ["System.Windows.Controls.InitializingNewItemEventArgs"] = [".ctor", "get_NewItem"],
        ["System.Windows.Controls.InitializingNewItemEventHandler"] = [".ctor", "Invoke"]
    };
    private readonly Stream stream;
    private readonly PEReader pe;
    internal readonly MetadataReader Reader;
    internal readonly string Identity;
    internal readonly string PublicKey;
    internal readonly List<(int Token, string DeclaringType, string Name, string Signature, string Opcode)> BindingTargets = [];
    internal Metadata(Stream source)
    {
        stream = source; pe = new PEReader(stream); Reader = pe.GetMetadataReader();
        Identity = AssemblyIdentity(Reader);
        PublicKey = Convert.ToHexString(Reader.GetBlobBytes(Reader.GetAssemblyDefinition().PublicKey));
    }
    internal static string AssemblyIdentity(MetadataReader reader)
    {
        var definition = reader.GetAssemblyDefinition();
        var name = new AssemblyName { Name = reader.GetString(definition.Name), Version = definition.Version,
            CultureName = definition.Culture.IsNil ? "" : reader.GetString(definition.Culture) };
        name.SetPublicKey(reader.GetBlobBytes(definition.PublicKey));
        return name.FullName!;
    }
    public void Dispose() { pe.Dispose(); stream.Dispose(); }
    private string RefIdentity(AssemblyReferenceHandle h)
    {
        var a = Reader.GetAssemblyReference(h);
        var name = new AssemblyName { Name = Reader.GetString(a.Name), Version = a.Version, CultureName = a.Culture.IsNil ? "" : Reader.GetString(a.Culture) };
        if ((a.Flags & AssemblyFlags.PublicKey) != 0) name.SetPublicKey(Reader.GetBlobBytes(a.PublicKeyOrToken));
        else name.SetPublicKeyToken(Reader.GetBlobBytes(a.PublicKeyOrToken));
        return name.FullName!;
    }
    internal string TypeName(EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(Reader, (TypeDefinitionHandle)h, 0),
        HandleKind.TypeReference => GetTypeFromReference(Reader, (TypeReferenceHandle)h, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(Reader, null, (TypeSpecificationHandle)h, 0),
        _ => throw new InvalidDataException("Unsupported type handle: " + h.Kind)
    };
    private static string Signature(MethodSignature<string> sig) => sig.Header.RawValue + ":" + sig.GenericParameterCount + ":" + sig.RequiredParameterCount + "(" + string.Join(",", sig.ParameterTypes) + ")->" + sig.ReturnType;
    private (TypeDefinitionHandle Handle, TypeDefinition Type, string Name)[] Selected()
    {
        var names = Types[new AssemblyName(Identity).Name!];
        var result = Reader.TypeDefinitions.Select(h => (Handle: h, Type: Reader.GetTypeDefinition(h)))
            .Select(x => (x.Handle, x.Type, Name: Reader.GetString(x.Type.Namespace) + "." + Reader.GetString(x.Type.Name)))
            .Where(x => names.Contains(x.Name, StringComparer.Ordinal)).ToArray();
        if (result.Length != names.Length || result.Any(x => (x.Type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public))
            throw new InvalidDataException("All selected public physical TypeDefs are required: " + Identity);
        return result;
    }
    internal string[] MethodKeys() => Selected().Where(x => Members.ContainsKey(x.Name)).SelectMany(x =>
    {
        var methods = x.Type.GetMethods().Select(Reader.GetMethodDefinition).Where(m => Members[x.Name].Contains(Reader.GetString(m.Name), StringComparer.Ordinal)).ToArray();
        if (methods.Length != Members[x.Name].Length || methods.Any(m => (m.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public || (m.Attributes & MethodAttributes.Static) != 0))
            throw new InvalidDataException("Exact selected public instance member set required: " + x.Name);
        return methods.Select(m => TypeName(x.Handle) + "::" + Reader.GetString(m.Name) + ":" + Signature(m.DecodeSignature(this, null)));
    }).Order(StringComparer.Ordinal).ToArray();
    internal string AbiContract() => JsonSerializer.Serialize(new
    {
        types = Selected().OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => new
        {
            name = TypeName(x.Handle), baseType = x.Type.BaseType.IsNil ? "" : TypeName(x.Type.BaseType),
            flags = (int)(x.Type.Attributes & (TypeAttributes.VisibilityMask | TypeAttributes.Sealed | TypeAttributes.Interface | TypeAttributes.Abstract))
        }).ToArray(),
        methods = MethodKeys()
    });
    private static readonly IReadOnlyDictionary<ushort, OpCode> Opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!).GroupBy(o => unchecked((ushort)o.Value)).ToDictionary(g => g.Key, g => g.First());
    private IEnumerable<(OpCode Op, EntityHandle Token)> Instructions(MethodDefinition method)
    {
        if (method.RelativeVirtualAddress == 0) yield break;
        var bytes = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
        for (var offset = 0; offset < bytes.Length;)
        {
            ushort value = bytes[offset++]; if (value == 0xfe) value = (ushort)(0xfe00 | bytes[offset++]);
            if (!Opcodes.TryGetValue(value, out var op)) throw new InvalidDataException("Unknown IL opcode.");
            var count = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => checked(4 + 4 * BitConverter.ToInt32(bytes, offset)),
                _ => 4
            };
            if (count < 0 || offset + count > bytes.Length) throw new InvalidDataException("Malformed IL operand.");
            var token = op.OperandType is OperandType.InlineMethod or OperandType.InlineType or OperandType.InlineTok ? MetadataTokens.EntityHandle(BitConverter.ToInt32(bytes, offset)) : default;
            yield return (op, token); offset += count;
        }
    }
    internal string CallerContract(IReadOnlyDictionary<string, Metadata> references)
    {
        var ownedRefs = Reader.AssemblyReferences.Where(h => Program.ReferenceHashes.ContainsKey(Reader.GetString(Reader.GetAssemblyReference(h).Name))).ToArray();
        if (ownedRefs.Length != 2 || ownedRefs.Select(h => Reader.GetString(Reader.GetAssemblyReference(h).Name)).Distinct().Count() != 2 || ownedRefs.Any(h => RefIdentity(h) != references[Reader.GetString(Reader.GetAssemblyReference(h).Name)].Identity))
            throw new InvalidDataException("Caller requires two exact genuine AssemblyRefs.");
        if (Reader.AssemblyReferences.Any(h => Program.WpfName(Reader.GetString(Reader.GetAssemblyReference(h).Name)) && !ownedRefs.Contains(h)))
            throw new InvalidDataException("Caller has an unexpected WPF AssemblyRef.");
        var expected = references.Values.SelectMany(m => m.MethodKeys()).Order(StringComparer.Ordinal).ToArray();
        if (expected.Length != 20) throw new InvalidDataException("Expected 20 genuine selected member signatures.");
        var called = new List<string>();
        foreach (var handle in Reader.MethodDefinitions)
        foreach (var instruction in Instructions(Reader.GetMethodDefinition(handle)))
        {
            if (instruction.Token.Kind != HandleKind.MemberReference || instruction.Op != OpCodes.Call && instruction.Op != OpCodes.Callvirt && instruction.Op != OpCodes.Newobj) continue;
            var member = Reader.GetMemberReference((MemberReferenceHandle)instruction.Token);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var parent = TypeName(member.Parent); var simple = parent.Split(", ")[0];
            if (!Members.ContainsKey(simple)) continue;
            if ((Reader.GetMethodDefinition(handle).ImplAttributes & MethodImplAttributes.NoInlining) == 0)
                throw new InvalidDataException("Every selected typed callsite must be in a NoInlining method.");
            var name = Reader.GetString(member.Name); var signature = Signature(member.DecodeMethodSignature(this, null));
            var expectedOpcode = name == ".ctor" ? OpCodes.Newobj : simple == "System.Windows.Interop.MSG" ? OpCodes.Call : OpCodes.Callvirt;
            if (instruction.Op != expectedOpcode)
                throw new InvalidDataException("Expected direct typed constructor/getter/Invoke callsites.");
            called.Add(parent + "::" + name + ":" + signature);
            BindingTargets.Add((MetadataTokens.GetToken(instruction.Token), parent, name, signature, instruction.Op.Name!));
        }
        if (!called.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).SequenceEqual(expected) || BindingTargets.Select(t => t.Token).Distinct().Count() != 20)
            throw new InvalidDataException("Exactly 20 distinct selected genuine MemberRefs must have typed callsites.");
        var selectedRefs = Reader.MemberReferences.Where(h =>
        {
            var m = Reader.GetMemberReference(h);
            return m.Parent.Kind == HandleKind.TypeReference && Members.ContainsKey(TypeName(m.Parent).Split(", ")[0]);
        }).Select(h => MetadataTokens.GetToken(h)).Order().ToArray();
        if (!selectedRefs.SequenceEqual(BindingTargets.Select(t => t.Token).Distinct().Order()))
            throw new InvalidDataException("Every selected MemberRef must be a checked emitted typed callsite.");
        return JsonSerializer.Serialize(new { assemblyRefs = ownedRefs.Select(RefIdentity).Order(StringComparer.Ordinal).ToArray(), selectedMemberRefs = selectedRefs.Length, selectedCallsiteCount = BindingTargets.Count, selectedCallsites = BindingTargets.Select(t => new { t.Token, t.DeclaringType, t.Name, t.Signature, t.Opcode }).ToArray(), emittedSignatures = called.Distinct().Order(StringComparer.Ordinal).ToArray(), msgAccessors = 14, payloadConstructors = 1, getters = 1, delegateConstructors = 2, delegateInvokes = 2 }, new JsonSerializerOptions { WriteIndented = true });
    }
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte kind) { var t = r.GetTypeDefinition(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name) + ", " + Identity; }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte kind)
    {
        var t = r.GetTypeReference(h); if (t.ResolutionScope.Kind != HandleKind.AssemblyReference) throw new InvalidDataException("Nested/module TypeRef outside fixture.");
        return r.GetString(t.Namespace) + "." + r.GetString(t.Name) + ", " + RefIdentity((AssemblyReferenceHandle)t.ResolutionScope);
    }
    public string GetTypeFromSpecification(MetadataReader r, object? context, TypeSpecificationHandle h, byte kind) => r.GetTypeSpecification(h).DecodeSignature(this, context);
    public string GetPrimitiveType(PrimitiveTypeCode code) => code.ToString();
    public string GetArrayType(string element, ArrayShape shape) => element + "[" + shape.Rank + ";" + string.Join(",", shape.Sizes) + ";" + string.Join(",", shape.LowerBounds) + "]";
    public string GetByReferenceType(string element) => element + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => throw new InvalidDataException("Unexpected function pointer.");
    public string GetGenericInstantiation(string generic, ImmutableArray<string> args) => generic + "<" + string.Join(",", args) + ">";
    public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? context, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodified, bool required) => unmodified + (required ? " modreq(" : " modopt(") + modifier + ")";
    public string GetPinnedType(string element) => element + " pinned";
    public string GetPointerType(string element) => element + "*";
    public string GetSZArrayType(string element) => element + "[]";
}
