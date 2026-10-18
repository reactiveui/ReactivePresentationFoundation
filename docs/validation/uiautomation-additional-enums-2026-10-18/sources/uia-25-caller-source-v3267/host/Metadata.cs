using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

// Canonical symbolic signatures resolve tokens before comparison; CA value blobs remain exact.
internal sealed class Metadata : IDisposable, ISignatureTypeProvider<string, object?>
{
    internal static readonly string[] Names = ["AsyncContentLoadedState", "AutomationNotificationKind",
        "AutomationNotificationProcessing", "DockPosition", "ExpandCollapseState", "OrientationType",
        "RowOrColumnMajor", "ScrollAmount", "StructureChangeType", "SupportedTextSelection",
        "SynchronizedInputType", "ToggleState", "TreeScope", "WindowInteractionState", "WindowVisualState",
        "TextPatternRangeEndpoint", "TextUnit", "AnimationStyle", "BulletStyle", "CapStyle",
        "FlowDirections", "HorizontalTextAlignment", "OutlineStyles", "TextDecorationLineStyle", "ProviderOptions"];
    private static string FullName(string name) => "System.Windows.Automation." +
        (name switch
        {
            "TextPatternRangeEndpoint" or "TextUnit" or "AnimationStyle" or "BulletStyle" or "CapStyle" or
                "FlowDirections" or "HorizontalTextAlignment" or "OutlineStyles" or "TextDecorationLineStyle" => "Text.",
            "ProviderOptions" => "Provider.",
            _ => ""
        }) + name;
    private readonly FileStream stream;
    private readonly PEReader pe;
    internal readonly MetadataReader Reader;
    internal readonly string Identity;
    internal readonly string PublicKey;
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
    private string[] Attributes(CustomAttributeHandleCollection handles) => handles.Select(h =>
    {
        var a = Reader.GetCustomAttribute(h);
        if (a.Constructor.Kind != HandleKind.MemberReference) throw new InvalidDataException("Unexpected local attribute constructor.");
        var c = Reader.GetMemberReference((MemberReferenceHandle)a.Constructor);
        var sig = c.DecodeMethodSignature(this, null);
        return TypeName(c.Parent) + "::" + Reader.GetString(c.Name) + ":" + sig.Header.RawValue + ":" +
            sig.GenericParameterCount + ":" + sig.RequiredParameterCount + "(" + string.Join(",", sig.ParameterTypes) + ")->" +
            sig.ReturnType + ":" + Convert.ToHexString(Reader.GetBlobBytes(a.Value));
    }).Order(StringComparer.Ordinal).ToArray();
    private object? Constant(ConstantHandle h)
    {
        if (h.IsNil) return null;
        var c = Reader.GetConstant(h);
        return new { type = c.TypeCode.ToString(), blob = Convert.ToHexString(Reader.GetBlobBytes(c.Value)) };
    }
    internal string Contracts(bool candidate)
    {
        var selected = Reader.TypeDefinitions.Select(h => (h, t: Reader.GetTypeDefinition(h)))
            .Where(x => Names.Select(FullName).Contains(Reader.GetString(x.t.Namespace) + "." + Reader.GetString(x.t.Name)))
            .ToArray();
        if (selected.Length != 25) throw new InvalidDataException("Exactly twenty-five selected enum TypeDefs required.");
        if (candidate)
        {
            var types = Reader.TypeDefinitions.Where(h => Reader.GetString(Reader.GetTypeDefinition(h).Name) != "<Module>").ToArray();
            if (types.Length != 25 || Reader.ExportedTypes.Count != 0 || Reader.MethodDefinitions.Count != 0)
                throw new InvalidDataException("Candidate must have exactly twenty-five physical enum TypeDefs, no forwarders or methods.");
        }
        return JsonSerializer.Serialize(selected.OrderBy(x => Reader.GetString(x.t.Name), StringComparer.Ordinal).Select(x =>
        {
            var t = x.t;
            if (t.GetMethods().Count != 0 || t.GetProperties().Count != 0 || t.GetEvents().Count != 0 ||
                t.GetInterfaceImplementations().Count != 0 || t.GetGenericParameters().Count != 0 || t.GetNestedTypes().Any() ||
                t.BaseType.IsNil || !TypeName(t.BaseType).StartsWith("System.Enum, ", StringComparison.Ordinal))
                throw new InvalidDataException("Selected contract is not a plain enum.");
            var fields = t.GetFields().Select(fh =>
            {
                var f = Reader.GetFieldDefinition(fh);
                if (f.GetOffset() != -1 || f.GetRelativeVirtualAddress() != 0 || !f.GetMarshallingDescriptor().IsNil)
                    throw new InvalidDataException("Unexpected enum field offset/RVA/marshal.");
                return new { name = Reader.GetString(f.Name), flags = (int)f.Attributes,
                    signature = f.DecodeSignature(this, null), constant = Constant(f.GetDefaultValue()),
                    attributes = Attributes(f.GetCustomAttributes()) };
            }).OrderBy(f => f.name, StringComparer.Ordinal).ToArray();
            var underlying = fields.Single(f => f.name == "value__");
            if (underlying.signature != "Int32" || fields.Where(f => f.name != "value__").Any(f => f.constant is null))
                throw new InvalidDataException("Int32 backing field and all literal constants required.");
            return new { name = TypeName(x.h), flags = (int)t.Attributes, baseType = TypeName(t.BaseType),
                layout = new { size = t.GetLayout().Size, packingSize = t.GetLayout().PackingSize },
                attributes = Attributes(t.GetCustomAttributes()), fields };
        }));
    }
    internal string CallerContract(string expectedIdentity)
    {
        var refs = Reader.AssemblyReferences.Where(h => Reader.GetString(Reader.GetAssemblyReference(h).Name) == "UIAutomationTypes").ToArray();
        if (refs.Length != 1 || RefIdentity(refs[0]) != expectedIdentity) throw new InvalidDataException("Caller genuine AssemblyRef mismatch.");
        var scope = Reader.TypeDefinitions.Select(Reader.GetTypeDefinition).Single(t => Reader.GetString(t.Name) == "EnumSignatures");
        var fields = scope.GetFields().Select(h => Reader.GetFieldDefinition(h)).Select(f => f.DecodeSignature(this, null)).Order(StringComparer.Ordinal).ToArray();
        var expected = Names.Select(n => FullName(n) + ", " + expectedIdentity).Order(StringComparer.Ordinal).ToArray();
        var methods = scope.GetMethods().Select(Reader.GetMethodDefinition).Where(m => Reader.GetString(m.Name) == "Identity")
            .Select(m => m.DecodeSignature(this, null)).ToArray();
        if (!fields.SequenceEqual(expected) || methods.Length != 25 ||
            !methods.Select(m => m.ReturnType).Order(StringComparer.Ordinal).SequenceEqual(expected) ||
            methods.Any(m => m.ParameterTypes.Length != 1 || m.ParameterTypes[0] != m.ReturnType))
            throw new InvalidDataException("Caller must retain twenty-five typed fields and twenty-five typed method signatures.");
        return JsonSerializer.Serialize(new { assemblyRef = RefIdentity(refs[0]), fieldTypes = fields,
            methods = methods.Select(m => new { returns = m.ReturnType, parameters = m.ParameterTypes.ToArray() }).OrderBy(m => m.returns, StringComparer.Ordinal) });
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
