// Independently authored declaration-only inspection. No PE method body is read or invoked.
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class AncestryMetadata
{
    internal static int Run(string[] args)
    {
        if (args.Length != 6)
        {
            throw new ArgumentException("Supply exact WPF reference PresentationFramework/WindowsBase, prerequisite/proposed PresentationFramework, proposed RPF.WindowsBase and precompiled fixture paths.");
        }

        var application = new[] { args[0], args[2], args[3] }.Select(path => Describe(path, "System.Windows.Application")).ToArray();
        var dispatcherObject = new[] { args[1], args[4] }.Select(path => Describe(path, "System.Windows.Threading.DispatcherObject")).ToArray();
        var required = new[] { ".ctor", "get_Dispatcher", "CheckAccess", "VerifyAccess" };
        var fixture = DescribeFixture(args[5]);
        var inheritedShapesMatch = required.All(name => dispatcherObject[0].Methods.Where(method => method.Name == name).Select(method => method.Shape)
            .SequenceEqual(dispatcherObject[1].Methods.Where(method => method.Name == name).Select(method => method.Shape), StringComparer.Ordinal));
        var passed = application[0].ReferenceAssembly && dispatcherObject[0].ReferenceAssembly &&
            application[0].BaseType == application[2].BaseType && application[1].BaseType == "System.Object" &&
            application[2].DispatcherFields.Length == 0 && dispatcherObject[1].DispatcherFields.Length == 1 && inheritedShapesMatch && fixture.Passed;
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Declaration metadata only: actual Application ancestry, declared owner-reference fields, inherited DispatcherObject entry-point signatures and MainWindow attributes. No IL bodies, WPF runtime execution, default-value inference from missing attributes or full Application parity.",
            passed,
            inheritedShapesMatch,
            fixture,
            application,
            dispatcherObject,
            missingReferenceInterfaces = application[0].Interfaces.Except(application[2].Interfaces, StringComparer.Ordinal).ToArray(),
            mainWindowDefaultLimit = "A missing DefaultValueAttribute does not prove a runtime default. Public documentation says the first instantiated Window populates MainWindow and requires owner access; before-window null behavior is a scoped compatibility behavior verified on this candidate, without Windows WPF runtime execution.",
        }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }

    private static FixtureDescription DescribeFixture(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var names = new MetadataNames();
        var references = reader.AssemblyReferences.Select(reader.GetAssemblyReference)
            .Select(reference => new FixtureReference(reader.GetString(reference.Name), reference.Version.ToString(),
                Convert.ToHexStringLower(reader.GetBlobBytes(reference.PublicKeyOrToken)))).OrderBy(reference => reference.Name, StringComparer.Ordinal).ToArray();
        var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition).Single(method => reader.GetString(method.Name) == "RequireDispatcherObject");
        var constraints = method.GetGenericParameters().Select(reader.GetGenericParameter).SelectMany(parameter => parameter.GetConstraints())
            .Select(reader.GetGenericParameterConstraint).Select(constraint => names.EntityName(reader, constraint.Type)).ToArray();
        var passed = new[] { "PresentationFramework", "WindowsBase" }.All(name => references.Any(reference => reference.Name == name &&
            reference.Version == "10.0.0.0" && reference.PublicKeyToken == "31bf3856ad364e35")) &&
            references.All(reference => !reference.Name.StartsWith("RPF.", StringComparison.Ordinal)) &&
            constraints.SequenceEqual(new[] { "System.Windows.Threading.DispatcherObject" }, StringComparer.Ordinal);
        return new(Path.GetFullPath(path), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), passed, references, constraints);
    }

    private static Description Describe(string path, string name)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var names = new MetadataNames();
        var handle = reader.TypeDefinitions.Single(handle => names.GetTypeFromDefinition(reader, handle, 0) == name);
        var type = reader.GetTypeDefinition(handle);
        var methods = type.GetMethods().Select(reader.GetMethodDefinition)
            .Where(method => (method.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)
            .Select(method => new DeclaredMethod(reader.GetString(method.Name), Shape(reader, names, method))).OrderBy(method => method.Shape, StringComparer.Ordinal).ToArray();
        var fields = type.GetFields().Select(reader.GetFieldDefinition).Where(field => !field.Attributes.HasFlag(FieldAttributes.Static) && field.DecodeSignature(names, (object?)null) == "System.Windows.Threading.Dispatcher")
            .Select(field => reader.GetString(field.Name)).ToArray();
        var mainWindow = type.GetProperties().Select(reader.GetPropertyDefinition).Where(property => reader.GetString(property.Name) == "MainWindow")
            .SelectMany(property => property.GetCustomAttributes()).Select(reader.GetCustomAttribute)
            .Select(attribute => new { name = names.AttributeName(reader, attribute), valueBlob = Convert.ToHexStringLower(reader.GetBlobBytes(attribute.Value)) }).ToArray();
        var interfaces = type.GetInterfaceImplementations().Select(reader.GetInterfaceImplementation).Select(implementation => names.EntityName(reader, implementation.Interface)).Order(StringComparer.Ordinal).ToArray();
        var reference = reader.GetAssemblyDefinition().GetCustomAttributes().Select(reader.GetCustomAttribute)
            .Any(attribute => names.AttributeName(reader, attribute) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute");
        return new(Path.GetFullPath(path), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), name,
            names.EntityName(reader, type.BaseType), reference, interfaces, fields, methods, JsonSerializer.SerializeToElement(mainWindow));
    }

    private static string Shape(MetadataReader reader, MetadataNames names, MethodDefinition method)
    {
        var signature = method.DecodeSignature(names, (object?)null);
        return $"{method.Attributes & MethodAttributes.MemberAccessMask} {(method.Attributes.HasFlag(MethodAttributes.Static) ? "static" : "instance")} {signature.ReturnType} {reader.GetString(method.Name)}({string.Join(",", signature.ParameterTypes)})";
    }

    private sealed record DeclaredMethod(string Name, string Shape);
    private sealed record FixtureReference(string Name, string Version, string PublicKeyToken);
    private sealed record FixtureDescription(string Path, string Sha256, bool Passed, FixtureReference[] References, string[] Constraints);
    private sealed record Description(string Path, string Sha256, string Type, string BaseType, bool ReferenceAssembly, string[] Interfaces, string[] DispatcherFields, DeclaredMethod[] Methods, JsonElement MainWindowAttributes);
}

internal sealed class MetadataNames : ISignatureTypeProvider<string, object?>
{
    public string EntityName(MetadataReader reader, EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
        _ => handle.Kind.ToString(),
    };
    public string AttributeName(MetadataReader reader, CustomAttribute attribute) => attribute.Constructor.Kind == HandleKind.MemberReference
        ? EntityName(reader, reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent) : attribute.Constructor.Kind.ToString();
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "function-pointer";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType + " " + (isRequired ? "modreq" : "modopt") + "(" + modifier + ")";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeDefinition(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeReference(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
}
