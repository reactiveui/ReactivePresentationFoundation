using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "audit")
{
    using var stream = File.OpenRead(args[1]);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    var names = new Names();
    var typeHandle = metadata.TypeDefinitions.Single(handle => names.Name(metadata, handle) == args[2]);
    var type = metadata.GetTypeDefinition(typeHandle);
    var methods = type.GetMethods().Select(metadata.GetMethodDefinition).Select(method =>
    {
        var signature = method.DecodeSignature(names, (object?)null);
        return new { name = metadata.GetString(method.Name), attributes = method.Attributes.ToString(), returns = signature.ReturnType, parameters = signature.ParameterTypes };
    });
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        path = Path.GetFullPath(args[1]), sha256 = Hash(args[1]),
        scope = "Declaration metadata only; no PE method bodies, Microsoft implementation source or target execution.",
        name = names.Name(metadata, typeHandle), attributes = type.Attributes.ToString(), baseType = names.Name(metadata, type.BaseType),
        interfaces = type.GetInterfaceImplementations().Select(metadata.GetInterfaceImplementation).Select(item => names.Name(metadata, item.Interface)), methods,
        fields = type.GetFields().Select(metadata.GetFieldDefinition).Select(field => new { name = metadata.GetString(field.Name), attributes = field.Attributes.ToString(), type = field.DecodeSignature(names, (object?)null) }),
    }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

if (args[0] == "fixture-audit")
{
    using var stream = File.OpenRead(args[1]);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    var names = new Names();
    var references = metadata.AssemblyReferences.Select(metadata.GetAssemblyReference).Select(item => new
    {
        name = metadata.GetString(item.Name), version = item.Version.ToString(), publicKeyToken = Convert.ToHexStringLower(metadata.GetBlobBytes(item.PublicKeyOrToken)),
    }).ToArray();
    var collectionCalls = metadata.MemberReferences.Select(metadata.GetMemberReference)
        .Where(member => member.GetKind() is MemberReferenceKind.Method && metadata.GetString(member.Name) is "get_Parent" or "AddLogicalChild" or "RemoveLogicalChild" or "get_LogicalChildren" or "AddVisualChild" or "RemoveVisualChild")
        .Select(member => new { name = metadata.GetString(member.Name), signature = member.DecodeMethodSignature(names, (object?)null) })
        .Select(member => new { member.name, returns = member.signature.ReturnType, parameters = member.signature.ParameterTypes }).ToArray();
    var passed = references.Any(reference => reference.name == "PresentationFramework" && reference.version == "10.0.0.0" && reference.publicKeyToken == "31bf3856ad364e35") &&
        references.All(reference => !reference.name.StartsWith("RPF.", StringComparison.Ordinal)) &&
        collectionCalls.Any(member => member.name == "get_Parent" && member.returns == "System.Windows.DependencyObject") &&
        collectionCalls.Any(member => member.name == "AddLogicalChild" && member.returns == "System.Void" && member.parameters.SequenceEqual(new[] { "System.Object" })) &&
        collectionCalls.Any(member => member.name == "RemoveLogicalChild" && member.returns == "System.Void" && member.parameters.SequenceEqual(new[] { "System.Object" }));
    Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(args[1]), sha256 = Hash(args[1]), passed, references, collectionCalls }, new JsonSerializerOptions { WriteIndented = true }));
    return passed ? 0 : 1;
}

if (args[0] == "run")
{
    var context = new ProbeContext(Path.GetFullPath(args[1]));
    try
    {
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
        var method = assembly.GetType(args[3], throwOnError: true)!.GetMethod(args[4], BindingFlags.Public | BindingFlags.Static)!;
        var result = method.Invoke(null, null);
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, fixtureSha256 = Hash(args[2]), result }));
        return Equals(result, int.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture)) ? 0 : 1;
    }
    catch (Exception exception)
    {
        var original = exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
        Console.WriteLine(JsonSerializer.Serialize(new { passed = false, fixtureSha256 = Hash(args[2]), exceptionType = original.GetType().FullName, original.Message }));
        return 1;
    }
    finally { context.Unload(); }
}

if (args[0] == "invoke-instance")
{
    var context = new ProbeContext(Path.GetFullPath(args[1]));
    try
    {
        var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
        var type = fixture.GetType(args[3], throwOnError: true)!;
        var instance = Activator.CreateInstance(type);
        var framework = context.LoadFromAssemblyPath(Path.Combine(Path.GetFullPath(args[1]), "PresentationFramework.dll"));
        var child = Activator.CreateInstance(framework.GetType("System.Windows.FrameworkElement", throwOnError: true)!);
        type.GetMethod(args[4], BindingFlags.Public | BindingFlags.Instance)!.Invoke(instance, new[] { child });
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, fixtureSha256 = Hash(args[2]), method = args[4] }));
        return 0;
    }
    catch (Exception exception)
    {
        var original = exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
        Console.WriteLine(JsonSerializer.Serialize(new { passed = false, fixtureSha256 = Hash(args[2]), method = args[4], exceptionType = original.GetType().FullName, original.Message }));
        return 1;
    }
    finally { context.Unload(); }
}

throw new ArgumentException("Expected audit, fixture-audit or run mode.");

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

sealed class ProbeContext(string directory) : AssemblyLoadContext(isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var candidate = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
    }
}

sealed class Names : ISignatureTypeProvider<string, object?>
{
    public string Name(MetadataReader r, EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(r, (TypeDefinitionHandle)h, 0),
        HandleKind.TypeReference => GetTypeFromReference(r, (TypeReferenceHandle)h, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(r, null, (TypeSpecificationHandle)h, 0),
        _ => h.IsNil ? "" : throw new InvalidDataException("Unexpected type handle."),
    };
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) { var t = r.GetTypeDefinition(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name); }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) { var t = r.GetTypeReference(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name); }
    public string GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k) => r.GetTypeSpecification(h).DecodeSignature(this, c);
    public string GetPrimitiveType(PrimitiveTypeCode c) => "System." + c;
    public string GetSZArrayType(string e) => e + "[]";
    public string GetArrayType(string e, ArrayShape s) => e + "[" + new string(',', s.Rank - 1) + "]";
    public string GetByReferenceType(string e) => e + "&";
    public string GetPointerType(string e) => e + "*";
    public string GetPinnedType(string e) => e;
    public string GetGenericInstantiation(string g, ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">";
    public string GetGenericMethodParameter(object? c, int i) => "!!" + i;
    public string GetGenericTypeParameter(object? c, int i) => "!" + i;
    public string GetModifiedType(string m, string t, bool r) => t + (r ? " modreq(" : " modopt(") + m + ")";
    public string GetFunctionPointerType(MethodSignature<string> s) => "fn(" + string.Join(",", s.ParameterTypes) + ")->" + s.ReturnType;
}
