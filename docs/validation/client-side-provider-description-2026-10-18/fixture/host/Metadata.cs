// SPDX-License-Identifier: MIT
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;

// Deliberately bounded callable-member/typed-caller admission. Root owns full REF/runtime metadata parity.
internal sealed class Metadata : IDisposable, ISignatureTypeProvider<string, object?>
{
    internal const string Description = "System.Windows.Automation.ClientSideProviderDescription";
    internal const string Callback = "System.Windows.Automation.ClientSideProviderFactoryCallback";
    internal const string Flags = "System.Windows.Automation.ClientSideProviderMatchIndicator";
    internal const string Simple = "System.Windows.Automation.Provider.IRawElementProviderSimple";
    private readonly FileStream stream;
    private readonly PEReader pe;
    internal readonly MetadataReader Reader;
    internal readonly string Identity;
    internal readonly string PublicKey;
    internal readonly List<(int Token, string DeclaringType, string Name, string Signature)> BindingTargets = [];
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
        var name = new AssemblyName { Name = Reader.GetString(a.Name), Version = a.Version,
            CultureName = a.Culture.IsNil ? "" : Reader.GetString(a.Culture) };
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
    private static string Signature(MethodSignature<string> sig) => sig.Header.RawValue + ":" + sig.GenericParameterCount + ":" +
        sig.RequiredParameterCount + "(" + string.Join(",", sig.ParameterTypes) + ")->" + sig.ReturnType;
    private TypeDefinitionHandle RequireType(string name)
    {
        var found = Reader.TypeDefinitions.Where(h => TypeName(h) == name + ", " + Identity).ToArray();
        if (found.Length != 1 || (Reader.GetTypeDefinition(found[0]).Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public)
            throw new InvalidDataException("Exactly one public physical TypeDef required: " + name);
        return found[0];
    }
    internal void RequirePhysicalTypes()
    {
        if (new AssemblyName(Identity).Name == "UIAutomationClient")
        { RequireType(Description); RequireType(Callback); RequireType(Flags); }
        else if (new AssemblyName(Identity).Name == "UIAutomationTypes")
        {
            var type = Reader.GetTypeDefinition(RequireType(Simple));
            if ((type.Attributes & (TypeAttributes.Interface | TypeAttributes.Abstract)) != (TypeAttributes.Interface | TypeAttributes.Abstract))
                throw new InvalidDataException("Simple must be a physical interface in UIAutomationTypes.");
        }
        else throw new InvalidDataException("Unexpected physical owner.");
    }
    internal string[] MethodKeys()
    {
        var result = new List<string>();
        foreach (var name in new[] { Description, Callback })
        {
            var h = RequireType(name); var type = Reader.GetTypeDefinition(h);
            foreach (var mh in type.GetMethods())
            {
                var m = Reader.GetMethodDefinition(mh); var methodName = Reader.GetString(m.Name);
                if ((m.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
                var selected = name == Description ? methodName is ".ctor" or "get_ClientSideProviderFactoryCallback" or "get_ClassName" or "get_ImageName" or "get_Flags" : methodName is ".ctor" or "Invoke";
                if (!selected) continue;
                if ((m.Attributes & MethodAttributes.Static) != 0) throw new InvalidDataException("Selected callable must be instance member.");
                result.Add(TypeName(h) + "::" + methodName + ":" + Signature(m.DecodeSignature(this, null)));
            }
        }
        if (result.Count != 8 || result.Count(k => k.Contains("::get_", StringComparison.Ordinal)) != 4 || result.Count(k => k.Contains("::.ctor:", StringComparison.Ordinal)) != 3)
            throw new InvalidDataException("Expected two struct constructors, four getters, delegate constructor and Invoke.");
        return result.Order(StringComparer.Ordinal).ToArray();
    }
    private static readonly IReadOnlyDictionary<ushort, OpCode> Opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!).GroupBy(o => unchecked((ushort)o.Value)).ToDictionary(g => g.Key, g => g.First());
    private IEnumerable<(OpCode op, EntityHandle token)> Instructions(MethodDefinition method)
    {
        if (method.RelativeVirtualAddress == 0) throw new InvalidDataException("Caller method body missing.");
        var bytes = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
        for (var offset = 0; offset < bytes.Length;)
        {
            ushort value = bytes[offset++];
            if (value == 0xfe) value = (ushort)(0xfe00 | bytes[offset++]);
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
            var token = op.OperandType is OperandType.InlineMethod or OperandType.InlineType or OperandType.InlineTok
                ? MetadataTokens.EntityHandle(BitConverter.ToInt32(bytes, offset)) : default;
            yield return (op, token); offset += count;
        }
    }
    internal string CallerContract(IReadOnlyDictionary<string, Metadata> references)
    {
        var ownedRefs = Reader.AssemblyReferences.Where(h => Program.WpfName(Reader.GetString(Reader.GetAssemblyReference(h).Name))).ToArray();
        if (ownedRefs.Length != 2 || ownedRefs.Select(h => Reader.GetString(Reader.GetAssemblyReference(h).Name)).Distinct().Count() != 2 ||
            ownedRefs.Any(h => !references.TryGetValue(Reader.GetString(Reader.GetAssemblyReference(h).Name), out var r) || RefIdentity(h) != r.Identity))
            throw new InvalidDataException("Caller must emit exactly the two genuine Client/Types AssemblyRefs; WB is a compiler-only input.");
        string client(string type) => type + ", " + references["UIAutomationClient"].Identity;
        var simple = Simple + ", " + references["UIAutomationTypes"].Identity;
        var scope = Reader.TypeDefinitions.Select(Reader.GetTypeDefinition).Single(t => Reader.GetString(t.Name) == "TypedProbes");
        var methods = scope.GetMethods().Select(Reader.GetMethodDefinition).ToArray();
        foreach (var pair in new[] { (Name: "Identity", Type: client(Callback)), (Name: "SimpleIdentity", Type: simple) })
        {
            var sig = methods.Single(m => Reader.GetString(m.Name) == pair.Name).DecodeSignature(this, null);
            if (sig.Header.IsInstance || sig.GenericParameterCount != 0 || sig.ReturnType != pair.Type || sig.ParameterTypes.Length != 1 || sig.ParameterTypes[0] != pair.Type)
                throw new InvalidDataException("Exact genuine typed identity signature required: " + pair.Name);
        }
        var invoke = methods.Single(m => Reader.GetString(m.Name) == "Invoke").DecodeSignature(this, null);
        if (invoke.Header.IsInstance || invoke.ReturnType != simple || !invoke.ParameterTypes.SequenceEqual(new[] { client(Callback), "IntPtr", "Int32", "Int32" }))
            throw new InvalidDataException("Genuine callback/Simple/IntPtr/int/int signature required.");
        var called = new List<string>(); var ledger = new List<object>();
        foreach (var method in methods)
        foreach (var instruction in Instructions(method))
        {
            if (instruction.op != OpCodes.Call && instruction.op != OpCodes.Callvirt && instruction.op != OpCodes.Newobj) continue;
            if (instruction.token.Kind != HandleKind.MemberReference) continue;
            var member = Reader.GetMemberReference((MemberReferenceHandle)instruction.token); var parent = TypeName(member.Parent);
            if (parent != client(Description) && parent != client(Callback)) continue;
            var name = Reader.GetString(member.Name); var signature = Signature(member.DecodeMethodSignature(this, null));
            var opcode = name == ".ctor" ? OpCodes.Newobj : parent == client(Callback) ? OpCodes.Callvirt : OpCodes.Call;
            if (instruction.op != opcode) throw new InvalidDataException("Unexpected opcode for genuine typed callable.");
            called.Add(parent + "::" + name + ":" + signature);
            var token = MetadataTokens.GetToken(instruction.token);
            BindingTargets.Add((token, parent, name, signature));
            ledger.Add(new { callerMethod = Reader.GetString(method.Name), opcode = instruction.op.Name, token, parent, name, signature });
        }
        var expected = references["UIAutomationClient"].MethodKeys();
        if (!called.Order(StringComparer.Ordinal).SequenceEqual(expected))
            throw new InvalidDataException("Exactly one typed emitted MemberRef per required genuine constructor/getter/Invoke required.");
        return JsonSerializer.Serialize(new
        {
            assemblyRefs = Reader.AssemblyReferences.Select(RefIdentity).Order(StringComparer.Ordinal).ToArray(),
            typedCallback = client(Callback), typedProvider = simple, callbackParameters = new[] { "IntPtr", "Int32", "Int32" },
            required = expected, emitted = ledger, memberRefCount = 8,
            boundary = "Bounded genuine compiled callable/identity proof. Full REF and runtime exact metadata parity remains root-owned."
        }, new JsonSerializerOptions { WriteIndented = true });
    }
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte kind)
    { var t = r.GetTypeDefinition(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name) + ", " + Identity; }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte kind)
    {
        var t = r.GetTypeReference(h);
        if (t.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            var parent = GetTypeFromReference(r, (TypeReferenceHandle)t.ResolutionScope, kind);
            var separator = parent.IndexOf(", ", StringComparison.Ordinal);
            return parent[..separator] + "+" + r.GetString(t.Name) + parent[separator..];
        }
        if (t.ResolutionScope.Kind != HandleKind.AssemblyReference) throw new InvalidDataException("Module TypeRef outside this fixture.");
        return r.GetString(t.Namespace) + "." + r.GetString(t.Name) + ", " + RefIdentity((AssemblyReferenceHandle)t.ResolutionScope);
    }
    public string GetTypeFromSpecification(MetadataReader r, object? context, TypeSpecificationHandle h, byte kind) => r.GetTypeSpecification(h).DecodeSignature(this, context);
    public string GetPrimitiveType(PrimitiveTypeCode code) => code.ToString();
    public string GetArrayType(string element, ArrayShape shape) => element + "[" + shape.Rank + ";" + string.Join(",", shape.Sizes) + ";" + string.Join(",", shape.LowerBounds) + "]";
    public string GetByReferenceType(string element) => element + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => throw new InvalidDataException("Function pointer unexpected.");
    public string GetGenericInstantiation(string generic, ImmutableArray<string> args) => generic + "<" + string.Join(",", args) + ">";
    public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? context, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodified, bool required) => unmodified + (required ? " modreq(" : " modopt(") + modifier + ")";
    public string GetPinnedType(string element) => element + " pinned";
    public string GetPointerType(string element) => element + "*";
    public string GetSZArrayType(string element) => element + "[]";
}
