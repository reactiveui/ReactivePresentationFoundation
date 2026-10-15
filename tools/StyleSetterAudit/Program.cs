using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 1) throw new ArgumentException("Supply an exact reference or candidate PresentationFramework path.");
var path = Path.GetFullPath(args[0]);
using var stream = File.OpenRead(path);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var names = new MetadataNames();
var types = new[] { "System.Windows.SetterBase", "System.Windows.SetterBaseCollection", "System.Windows.Setter", "System.Windows.Style", "System.Windows.TriggerBase", "System.Windows.Trigger", "System.Windows.DataTrigger", "System.Windows.MultiTrigger", "System.Windows.MultiDataTrigger" };
var declarations = types.Select(name =>
{
    var handle = reader.TypeDefinitions.FirstOrDefault(handle => names.GetTypeFromDefinition(reader, handle, 0) == name);
    if (handle.IsNil) return new { name, exists = false, declaration = (object?)null };
    var type = reader.GetTypeDefinition(handle);
    var methods = type.GetMethods().Select(reader.GetMethodDefinition).Where(method => (method.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)
        .Select(method =>
        {
            var signature = method.DecodeSignature(names, (object?)null);
            return new { name = reader.GetString(method.Name), attributes = method.Attributes.ToString(), returns = signature.ReturnType, parameters = signature.ParameterTypes,
                parameterNames = method.GetParameters().Select(reader.GetParameter).Where(parameter => parameter.SequenceNumber != 0).Select(parameter => reader.GetString(parameter.Name)),
                customAttributes = method.GetCustomAttributes().Select(reader.GetCustomAttribute).Select(attribute => new { name = names.AttributeName(reader, attribute), blob = Convert.ToHexStringLower(reader.GetBlobBytes(attribute.Value)) }) };
        }).ToArray();
    var properties = type.GetProperties().Select(reader.GetPropertyDefinition).Select(property => new
    {
        name = reader.GetString(property.Name),
        type = property.DecodeSignature(names, (object?)null).ReturnType,
        customAttributes = property.GetCustomAttributes().Select(reader.GetCustomAttribute).Select(attribute => names.AttributeName(reader, attribute))
    }).ToArray();
    object declaration = new { baseType = type.BaseType.Kind == HandleKind.TypeSpecification
            ? names.GetTypeFromSpecification(reader, null, (TypeSpecificationHandle)type.BaseType, 0)
            : names.EntityName(reader, type.BaseType), attributes = type.Attributes.ToString(),
        interfaces = type.GetInterfaceImplementations().Select(reader.GetInterfaceImplementation).Select(implementation => names.EntityName(reader, implementation.Interface)),
        customAttributes = type.GetCustomAttributes().Select(reader.GetCustomAttribute).Select(attribute => names.AttributeName(reader, attribute)), methods, properties };
    return new { name, exists = true, declaration = (object?)declaration };
});
Console.WriteLine(JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))),
    referenceAssembly = reader.GetAssemblyDefinition().GetCustomAttributes().Select(reader.GetCustomAttribute)
        .Any(attribute => names.AttributeName(reader, attribute) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"),
    scope = "Public/protected declaration metadata only; no method bodies or Microsoft implementation source read.", declarations }, new JsonSerializerOptions { WriteIndented = true }));
