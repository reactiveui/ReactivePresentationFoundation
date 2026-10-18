// SPDX-License-Identifier: MIT
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;

// Token-independent symbolic signatures; attribute and explicit marshal blobs stay exact.
internal sealed class Metadata : IDisposable, ISignatureTypeProvider<string, object?>
{
    internal static readonly IReadOnlyDictionary<string, string[]> Types = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["UIAutomationTypes"] =
        [
            "System.Windows.Automation.Provider.IRawElementProviderSimple",
            "System.Windows.Automation.Provider.ITextRangeProvider",
        ],
        ["UIAutomationProvider"] =
        [
            "System.Windows.Automation.Provider.IDockProvider",
            "System.Windows.Automation.Provider.IExpandCollapseProvider",
            "System.Windows.Automation.Provider.IGridItemProvider",
            "System.Windows.Automation.Provider.IGridProvider",
            "System.Windows.Automation.Provider.IInvokeProvider",
            "System.Windows.Automation.Provider.IItemContainerProvider",
            "System.Windows.Automation.Provider.IMultipleViewProvider",
            "System.Windows.Automation.Provider.IRangeValueProvider",
            "System.Windows.Automation.Provider.IRawElementProviderAdviseEvents",
            "System.Windows.Automation.Provider.IRawElementProviderFragment",
            "System.Windows.Automation.Provider.IRawElementProviderFragmentRoot",
            "System.Windows.Automation.Provider.IRawElementProviderHwndOverride",
            "System.Windows.Automation.Provider.IScrollItemProvider",
            "System.Windows.Automation.Provider.IScrollProvider",
            "System.Windows.Automation.Provider.ISelectionItemProvider",
            "System.Windows.Automation.Provider.ISelectionProvider",
            "System.Windows.Automation.Provider.ISynchronizedInputProvider",
            "System.Windows.Automation.Provider.ITableItemProvider",
            "System.Windows.Automation.Provider.ITableProvider",
            "System.Windows.Automation.Provider.ITextProvider",
            "System.Windows.Automation.Provider.IToggleProvider",
            "System.Windows.Automation.Provider.ITransformProvider",
            "System.Windows.Automation.Provider.IValueProvider",
            "System.Windows.Automation.Provider.IVirtualizedItemProvider",
            "System.Windows.Automation.Provider.IWindowProvider",
        ],
    };
    private readonly FileStream stream;
    private readonly PEReader pe;
    internal readonly MetadataReader Reader;
    internal readonly string Identity;
    internal readonly string PublicKey;
    internal readonly List<(int Token, string DeclaringType, string Name)> BindingTargets = [];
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
    private string[] Attributes(CustomAttributeHandleCollection handles) => handles.Select(h =>
    {
        var a = Reader.GetCustomAttribute(h);
        if (a.Constructor.Kind != HandleKind.MemberReference) throw new InvalidDataException("Unexpected local attribute constructor.");
        var c = Reader.GetMemberReference((MemberReferenceHandle)a.Constructor);
        return TypeName(c.Parent) + "::" + Reader.GetString(c.Name) + ":" + Signature(c.DecodeMethodSignature(this, null)) + ":" + Convert.ToHexString(Reader.GetBlobBytes(a.Value));
    }).Order(StringComparer.Ordinal).ToArray();
    private string Blob(BlobHandle h) => h.IsNil ? "" : Convert.ToHexString(Reader.GetBlobBytes(h));
    private object? Constant(ConstantHandle h)
    {
        if (h.IsNil) return null;
        var c = Reader.GetConstant(h); return new { type = c.TypeCode.ToString(), blob = Blob(c.Value) };
    }
    private (TypeDefinitionHandle h, TypeDefinition t)[] Selected()
    {
        var names = Types[new AssemblyName(Identity).Name!];
        var selected = Reader.TypeDefinitions.Select(h => (h, t: Reader.GetTypeDefinition(h)))
            .Where(x => names.Contains(Reader.GetString(x.t.Namespace) + "." + Reader.GetString(x.t.Name), StringComparer.Ordinal))
            .OrderBy(x => Reader.GetString(x.t.Name), StringComparer.Ordinal).ToArray();
        if (selected.Length != names.Length) throw new InvalidDataException("All selected physical interface TypeDefs required: " + Identity);
        foreach (var x in selected)
        {
            if ((x.t.Attributes & (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract)) !=
                (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract) || !x.t.BaseType.IsNil ||
                x.t.GetFields().Count != 0 || x.t.GetEvents().Count != 0 || x.t.GetGenericParameters().Count != 0 || x.t.GetNestedTypes().Any())
                throw new InvalidDataException("Selected type must be a public nongeneric interface.");
            foreach (var mh in x.t.GetMethods())
            {
                var m = Reader.GetMethodDefinition(mh);
                if ((m.Attributes & (MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual | MethodAttributes.Static)) !=
                    (MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual) || m.RelativeVirtualAddress != 0 ||
                    (m.Attributes & MethodAttributes.PinvokeImpl) != 0 || !m.GetImport().Module.IsNil || m.GetGenericParameters().Count != 0)
                    throw new InvalidDataException("Every selected method must be abstract, public, instance and body-free.");
            }
        }
        return selected;
    }
    internal void RequirePhysicalGeometry()
    {
        foreach (var fullName in new[] { "System.Windows.Point", "System.Windows.Rect" })
            if (Reader.TypeDefinitions.Count(h => TypeName(h) == fullName + ", " + Identity) != 1)
                throw new InvalidDataException("WindowsBase must physically define geometry: " + fullName);
    }
    internal string[] MethodKeys() => Selected().SelectMany(x => x.t.GetMethods().Select(mh =>
    {
        var m = Reader.GetMethodDefinition(mh);
        return TypeName(x.h) + "::" + Reader.GetString(m.Name) + ":" + Signature(m.DecodeSignature(this, null));
    })).Order(StringComparer.Ordinal).ToArray();
    internal string AbiContract() => JsonSerializer.Serialize(Selected().Select(x => new
    {
        name = TypeName(x.h),
        interfaces = x.t.GetInterfaceImplementations().Select(h => TypeName(Reader.GetInterfaceImplementation(h).Interface)).Order(StringComparer.Ordinal).ToArray(),
        methods = x.t.GetMethods().Select(h =>
        {
            var m = Reader.GetMethodDefinition(h);
            return Reader.GetString(m.Name) + ":" + Signature(m.DecodeSignature(this, null));
        }).Order(StringComparer.Ordinal).ToArray(),
        properties = x.t.GetProperties().Select(h =>
        {
            var p = Reader.GetPropertyDefinition(h); var a = p.GetAccessors();
            return new { name = Reader.GetString(p.Name), signature = Signature(p.DecodeSignature(this, null)),
                getter = a.Getter.IsNil ? "" : Reader.GetString(Reader.GetMethodDefinition(a.Getter).Name),
                setter = a.Setter.IsNil ? "" : Reader.GetString(Reader.GetMethodDefinition(a.Setter).Name) };
        }).OrderBy(p => p.name, StringComparer.Ordinal).ToArray()
    }));
    // This raw REF comparison is retained independently of callable ABI; no metadata normalization.
    internal string RawContract() => JsonSerializer.Serialize(Selected().Select(x => new
    {
        name = TypeName(x.h), flags = (int)x.t.Attributes,
        layout = new { size = x.t.GetLayout().Size, packingSize = x.t.GetLayout().PackingSize },
        attributes = Attributes(x.t.GetCustomAttributes()),
        interfaces = x.t.GetInterfaceImplementations().Select(h =>
        {
            var i = Reader.GetInterfaceImplementation(h); return new { name = TypeName(i.Interface), attributes = Attributes(i.GetCustomAttributes()) };
        }).ToArray(),
        methods = x.t.GetMethods().Select(h =>
        {
            var m = Reader.GetMethodDefinition(h);
            return new { name = Reader.GetString(m.Name), flags = (int)m.Attributes, implFlags = (int)m.ImplAttributes,
                signature = Signature(m.DecodeSignature(this, null)), attributes = Attributes(m.GetCustomAttributes()),
                parameters = m.GetParameters().Select(ph =>
                {
                    var p = Reader.GetParameter(ph);
                    return new { index = p.SequenceNumber, name = Reader.GetString(p.Name), flags = (int)p.Attributes,
                        marshal = Blob(p.GetMarshallingDescriptor()), constant = Constant(p.GetDefaultValue()), attributes = Attributes(p.GetCustomAttributes()) };
                }).ToArray() };
        }).ToArray(),
        properties = x.t.GetProperties().Select(h =>
        {
            var p = Reader.GetPropertyDefinition(h); var a = p.GetAccessors();
            return new { name = Reader.GetString(p.Name), flags = (int)p.Attributes, signature = Signature(p.DecodeSignature(this, null)),
                constant = Constant(p.GetDefaultValue()), attributes = Attributes(p.GetCustomAttributes()),
                getter = a.Getter.IsNil ? "" : Reader.GetString(Reader.GetMethodDefinition(a.Getter).Name),
                setter = a.Setter.IsNil ? "" : Reader.GetString(Reader.GetMethodDefinition(a.Setter).Name),
                others = a.Others.Select(mh => Reader.GetString(Reader.GetMethodDefinition(mh).Name)).ToArray() };
        }).ToArray()
    }));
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
        var ownedRefs = Reader.AssemblyReferences.Where(h => Program.ReferenceHashes.ContainsKey(Reader.GetString(Reader.GetAssemblyReference(h).Name))).ToArray();
        if (ownedRefs.Length != 3 || ownedRefs.Select(h => Reader.GetString(Reader.GetAssemblyReference(h).Name)).Distinct().Count() != 3 ||
            ownedRefs.Any(h => RefIdentity(h) != references[Reader.GetString(Reader.GetAssemblyReference(h).Name)].Identity))
            throw new InvalidDataException("Caller requires all three exact genuine AssemblyRefs, including WindowsBase.");
        var expectedTypes = Types.SelectMany(p => p.Value.Select(t => t + ", " + references[p.Key].Identity)).Order(StringComparer.Ordinal).ToArray();
        var scope = Reader.TypeDefinitions.Select(Reader.GetTypeDefinition).Single(t => Reader.GetString(t.Name) == "InterfaceSignatures");
        var methods = scope.GetMethods().Select(Reader.GetMethodDefinition).Where(m => Reader.GetString(m.Name) == "Identity").Select(m => m.DecodeSignature(this, null)).ToArray();
        if (methods.Length != 27 || !methods.Select(m => m.ReturnType).Order(StringComparer.Ordinal).SequenceEqual(expectedTypes) ||
            methods.Any(m => m.Header.IsInstance || m.GenericParameterCount != 0 || m.ParameterTypes.Length != 1 || m.ParameterTypes[0] != m.ReturnType))
            throw new InvalidDataException("Twenty-seven exact genuine typed Identity signatures required.");
        var exercise = Reader.TypeDefinitions.Select(Reader.GetTypeDefinition).Single(t => Reader.GetString(t.Name) == "InterfaceExercise");
        var run = exercise.GetMethods().Select(Reader.GetMethodDefinition).Single(m => Reader.GetString(m.Name) == "Run");
        var typeofTypes = Instructions(run).Where(i => i.op == OpCodes.Ldtoken && i.token.Kind == HandleKind.TypeReference)
            .Select(i => TypeName(i.token)).Where(expectedTypes.Contains).Order(StringComparer.Ordinal).ToArray();
        if (!typeofTypes.SequenceEqual(expectedTypes)) throw new InvalidDataException("All twenty-seven genuine typeof tokens required exactly once in Run.");
        var expectedMethods = references.Where(p => Types.ContainsKey(p.Key)).SelectMany(p => p.Value.MethodKeys()).Order(StringComparer.Ordinal).ToArray();
        if (expectedMethods.Length != 110 || expectedMethods.Count(k => k.Contains("::get_", StringComparison.Ordinal)) != 45)
            throw new InvalidDataException("Genuine selected declared method counts differ from 65 methods + 45 getters.");
        var callsites = Reader.TypeDefinitions.Select(Reader.GetTypeDefinition).Single(t => Reader.GetString(t.Name) == "CompileOnlyCallsites");
        var called = new List<string>();
        var coveredTypes = new List<string>();
        foreach (var handle in callsites.GetMethods())
        {
            var method = Reader.GetMethodDefinition(handle);
            var sig = method.DecodeSignature(this, null);
            if (sig.Header.IsInstance || sig.ReturnType != "Void" || sig.ParameterTypes.Length != 1 || !expectedTypes.Contains(sig.ParameterTypes[0]))
                throw new InvalidDataException("One typed compile-only method per interface required.");
            coveredTypes.Add(sig.ParameterTypes[0]);
            foreach (var instruction in Instructions(method))
            {
                if (instruction.op != OpCodes.Callvirt || instruction.token.Kind != HandleKind.MemberReference) continue;
                var member = Reader.GetMemberReference((MemberReferenceHandle)instruction.token);
                var parent = TypeName(member.Parent);
                if (!expectedTypes.Contains(parent)) continue;
                if (parent != sig.ParameterTypes[0]) throw new InvalidDataException("Callsite must call its declared interface, not an inherited duplicate.");
                called.Add(parent + "::" + Reader.GetString(member.Name) + ":" + Signature(member.DecodeMethodSignature(this, null)));
                BindingTargets.Add((MetadataTokens.GetToken(instruction.token), parent, Reader.GetString(member.Name)));
            }
        }
        if (!coveredTypes.Order(StringComparer.Ordinal).SequenceEqual(expectedTypes) || !called.Order(StringComparer.Ordinal).SequenceEqual(expectedMethods))
            throw new InvalidDataException("Exactly one emitted callvirt for every declared genuine method/getter is required.");
        return JsonSerializer.Serialize(new
        {
            assemblyRefs = ownedRefs.Select(RefIdentity).Order(StringComparer.Ordinal).ToArray(),
            identityTypes = expectedTypes, typeofTypes, emittedCallvirt = called.Order(StringComparer.Ordinal).ToArray(),
            interfaceCount = 27, abstractClrMethods = 110, ordinaryMethods = 65, getters = 45,
            boundary = "Compiled callsite and typed signature coverage only; provider callsites are never invoked."
        }, new JsonSerializerOptions { WriteIndented = true });
    }
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte kind)
    { var t = r.GetTypeDefinition(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name) + ", " + Identity; }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte kind)
    {
        var t = r.GetTypeReference(h);
        if (t.ResolutionScope.Kind != HandleKind.AssemblyReference) throw new InvalidDataException("Nested/module TypeRef outside this fixture.");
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
