using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

internal sealed class AssemblyDeclarations
{
    private readonly Signatures decoder = new();

    internal AssemblyShape Read(string path, HashSet<string>? methodFilter)
    {
        using var input = File.OpenRead(path);
        using var pe = new PEReader(input);
        var reader = pe.GetMetadataReader();
        var definition = reader.GetAssemblyDefinition();
        var owner = reader.GetString(definition.Name);
        // AssemblyName reads identity metadata; no target assembly is loaded or invoked.
        var token = Convert.ToHexStringLower(AssemblyName.GetAssemblyName(path).GetPublicKeyToken() ?? []);
        var result = new AssemblyShape(Path.GetFullPath(path), AuditFiles.Hash(path), new FileInfo(path).Length, owner, definition.Version.ToString(), token, [], []);
        foreach (var handle in reader.TypeDefinitions)
        {
            if (!Accessible(reader, handle)) continue;
            var type = reader.GetTypeDefinition(handle);
            var baseType = decoder.Name(reader, type.BaseType);
            if ((type.Attributes & TypeAttributes.ClassSemanticsMask) == TypeAttributes.Interface || baseType is "System.ValueType" or "System.Enum" or "System.Delegate" or "System.MulticastDelegate") continue;
            var name = decoder.GetTypeFromDefinition(reader, handle, 0);
            ReadDisposableMappings(reader, type, name, result.PublicDisposableMappings);
            var methods = methodFilter is null || methodFilter.Contains(name) ? Methods(reader, type) : [];
            var interfaces = type.GetInterfaceImplementations().Select(h => decoder.Name(reader, reader.GetInterfaceImplementation(h).Interface)).Order(StringComparer.Ordinal).ToArray();
            result.Types.Add(new(name, owner, type.Attributes.ToString(), (type.Attributes & TypeAttributes.VisibilityMask).ToString(), type.Attributes.HasFlag(TypeAttributes.Sealed), type.Attributes.HasFlag(TypeAttributes.Abstract), type.Attributes.HasFlag(TypeAttributes.Sealed) && type.Attributes.HasFlag(TypeAttributes.Abstract), baseType, interfaces, Generics(reader, type.GetGenericParameters()), methods));
        }
        foreach (var h in reader.ExportedTypes)
        {
            var exported = reader.GetExportedType(h);
            result.Forwarders.Add(new(ExportName(reader, h), owner, exported.Attributes.ToString(), exported.Implementation.Kind.ToString(), ExportDestination(reader, h)));
        }
        return result;
    }

    private List<MethodShape> Methods(MetadataReader reader, TypeDefinition type)
    {
        var result = new List<MethodShape>();
        foreach (var handle in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(handle);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access is not (MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)) continue;
            var signature = method.DecodeSignature(decoder, (object?)null);
            var name = reader.GetString(method.Name);
            var key = $"{name}``{signature.GenericParameterCount}[cc={signature.Header.RawValue};required={signature.RequiredParameterCount}]({string.Join(',', signature.ParameterTypes)})->{signature.ReturnType}";
            var parameters = method.GetParameters().Select(h => Parameter(reader, reader.GetParameter(h))).ToArray();
            result.Add(new(name, key, method.Attributes.ToString(), access.ToString(), method.Attributes.HasFlag(MethodAttributes.Virtual), method.Attributes.HasFlag(MethodAttributes.Final), method.Attributes.HasFlag(MethodAttributes.NewSlot), method.Attributes.HasFlag(MethodAttributes.Abstract), method.Attributes.HasFlag(MethodAttributes.Static), signature.ReturnType, signature.ParameterTypes.ToArray(), parameters, Generics(reader, method.GetGenericParameters())));
        }
        return result;
    }

    private void ReadDisposableMappings(MetadataReader reader, TypeDefinition type, string name, List<object> output)
    {
        foreach (var handle in type.GetMethodImplementations())
        {
            var mapping = reader.GetMethodImplementation(handle);
            if (mapping.MethodDeclaration.Kind != HandleKind.MemberReference || mapping.MethodBody.Kind != HandleKind.MethodDefinition) continue;
            var declaration = reader.GetMemberReference((MemberReferenceHandle)mapping.MethodDeclaration);
            if (decoder.Name(reader, declaration.Parent) != "System.IDisposable") continue;
            var implementation = reader.GetMethodDefinition((MethodDefinitionHandle)mapping.MethodBody);
            var declaredSignature = declaration.DecodeMethodSignature(decoder, (object?)null);
            var signature = implementation.DecodeSignature(decoder, (object?)null);
            output.Add(new { type = name, owner = reader.GetString(reader.GetAssemblyDefinition().Name), interfaceType = "System.IDisposable", interfaceMethod = reader.GetString(declaration.Name), interfaceReturn = declaredSignature.ReturnType, interfaceParameters = declaredSignature.ParameterTypes, implementationMethod = reader.GetString(implementation.Name), implementationFlags = implementation.Attributes.ToString(), implementationReturn = signature.ReturnType, implementationParameters = signature.ParameterTypes });
        }
    }

    private static ParameterShape Parameter(MetadataReader reader, Parameter parameter)
    {
        var constant = parameter.GetDefaultValue();
        string? value = null;
        if (!constant.IsNil)
        {
            var data = reader.GetConstant(constant);
            value = data.TypeCode + ":" + Convert.ToHexStringLower(reader.GetBlobBytes(data.Value));
        }
        return new(parameter.SequenceNumber, reader.GetString(parameter.Name), parameter.Attributes.ToString(), value);
    }

    private GenericShape[] Generics(MetadataReader reader, GenericParameterHandleCollection parameters) => parameters.Select(h =>
    {
        var parameter = reader.GetGenericParameter(h);
        return new GenericShape(parameter.Index, parameter.Attributes.ToString(), parameter.GetConstraints().Select(ch => decoder.Name(reader, reader.GetGenericParameterConstraint(ch).Type)).Order(StringComparer.Ordinal).ToArray());
    }).ToArray();

    private static bool Accessible(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        var access = type.Attributes & TypeAttributes.VisibilityMask;
        var declaring = type.GetDeclaringType();
        return declaring.IsNil ? access == TypeAttributes.Public : (access is TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem) && Accessible(reader, declaring);
    }

    private static string ExportName(MetadataReader reader, ExportedTypeHandle handle)
    {
        var type = reader.GetExportedType(handle);
        var name = reader.GetString(type.Name);
        var space = reader.GetString(type.Namespace);
        return type.Implementation.Kind == HandleKind.ExportedType ? ExportName(reader, (ExportedTypeHandle)type.Implementation) + "+" + name : space.Length == 0 ? name : space + "." + name;
    }

    private static string? ExportDestination(MetadataReader reader, ExportedTypeHandle handle)
    {
        var type = reader.GetExportedType(handle);
        return type.Implementation.Kind switch
        {
            HandleKind.AssemblyReference => reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)type.Implementation).Name),
            HandleKind.ExportedType => ExportDestination(reader, (ExportedTypeHandle)type.Implementation),
            _ => null,
        };
    }
}
