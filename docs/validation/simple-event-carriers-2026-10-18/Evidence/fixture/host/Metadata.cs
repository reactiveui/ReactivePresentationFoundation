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
        ["WindowsBase"] = ["System.Windows.Size"],
        ["PresentationCore"] = ["System.Windows.AutoResizedEventArgs", "System.Windows.AutoResizedEventHandler"],
        ["ReachFramework"] = ["System.Windows.Xps.Packaging.PackagingAction", "System.Windows.Xps.Packaging.PackagingProgressEventArgs", "System.Windows.Xps.Packaging.PackagingProgressEventHandler"]
    };
    private static readonly IReadOnlyDictionary<string, string[]> Members = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["System.Windows.AutoResizedEventArgs"] = [".ctor", "get_Size"],
        ["System.Windows.AutoResizedEventHandler"] = [".ctor", "Invoke"],
        ["System.Windows.Xps.Packaging.PackagingProgressEventArgs"] = [".ctor", "get_Action", "get_NumberCompleted"],
        ["System.Windows.Xps.Packaging.PackagingProgressEventHandler"] = [".ctor", "Invoke"]
    };
    private readonly FileStream stream;
    private readonly PEReader pe;
    internal readonly MetadataReader Reader;
    internal readonly string Identity;
    internal readonly string PublicKey;
    internal readonly List<(int Token, string DeclaringType, string Name, string Signature, string Opcode)> BindingTargets = [];
    internal Metadata(string path)
    {
        stream = File.OpenRead(path); pe = new PEReader(stream); Reader = pe.GetMetadataReader();
        Identity = AssemblyName.GetAssemblyName(path).FullName!;
        PublicKey = Convert.ToHexString(Reader.GetBlobBytes(Reader.GetAssemblyDefinition().PublicKey));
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
        if (ownedRefs.Length != 3 || ownedRefs.Select(h => Reader.GetString(Reader.GetAssemblyReference(h).Name)).Distinct().Count() != 3 || ownedRefs.Any(h => RefIdentity(h) != references[Reader.GetString(Reader.GetAssemblyReference(h).Name)].Identity))
            throw new InvalidDataException("Caller requires three exact genuine AssemblyRefs.");
        var expected = references.Values.SelectMany(m => m.MethodKeys()).Order(StringComparer.Ordinal).ToArray();
        if (expected.Length != 9) throw new InvalidDataException("Expected nine genuine selected member signatures.");
        var called = new List<string>();
        foreach (var handle in Reader.MethodDefinitions)
        foreach (var instruction in Instructions(Reader.GetMethodDefinition(handle)))
        {
            if (instruction.Token.Kind != HandleKind.MemberReference || instruction.Op != OpCodes.Call && instruction.Op != OpCodes.Callvirt && instruction.Op != OpCodes.Newobj) continue;
            var member = Reader.GetMemberReference((MemberReferenceHandle)instruction.Token);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var parent = TypeName(member.Parent); var simple = parent.Split(", ")[0];
            if (!Members.ContainsKey(simple)) continue;
            var name = Reader.GetString(member.Name); var signature = Signature(member.DecodeMethodSignature(this, null));
            if ((name == ".ctor" && instruction.Op != OpCodes.Newobj) || (name != ".ctor" && instruction.Op != OpCodes.Callvirt))
                throw new InvalidDataException("Expected direct typed constructor/getter/Invoke callsites.");
            called.Add(parent + "::" + name + ":" + signature);
            BindingTargets.Add((MetadataTokens.GetToken(instruction.Token), parent, name, signature, instruction.Op.Name!));
        }
        if (!called.Order(StringComparer.Ordinal).SequenceEqual(expected)) throw new InvalidDataException("Exactly one emitted callsite per selected genuine member required.");
        return JsonSerializer.Serialize(new { assemblyRefs = ownedRefs.Select(RefIdentity).Order(StringComparer.Ordinal).ToArray(), selectedCallsites = BindingTargets.Select(t => new { t.Token, t.DeclaringType, t.Name, t.Signature, t.Opcode }).ToArray(), emittedSignatures = called.Order(StringComparer.Ordinal).ToArray(), payloadConstructors = 2, getters = 3, delegateConstructors = 2, delegateInvokes = 2 }, new JsonSerializerOptions { WriteIndented = true });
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
