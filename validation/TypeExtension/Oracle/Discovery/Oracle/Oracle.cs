using System.ComponentModel;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace TypeConverterIdentity;

// SOURCE ONLY. One class-converter query per fresh process, before any property query.
public static class Oracle
{
    public static object Run(string queryKind, string expectedPath, string expectedSha)
    {
        var assembly = typeof(TypeExtension).Assembly;
        var path = Path.GetFullPath(assembly.Location);
        var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (path != expectedPath || sha != expectedSha
            || assembly.GetCustomAttributesData().Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
        {
            throw new InvalidDataException("Exact official implementation guard failed.");
        }

        var derived = queryKind.StartsWith("derived", StringComparison.Ordinal);
        TypeExtension instance = derived ? new DerivedExtension() : new TypeExtension();
        var componentType = derived ? typeof(DerivedExtension) : typeof(TypeExtension);
        var converter = queryKind.EndsWith("-type", StringComparison.Ordinal)
            ? TypeDescriptor.GetConverter(componentType) : TypeDescriptor.GetConverter(instance);

        // Read public attributes/properties only after the single class query.
        var converterAttribute = componentType.GetCustomAttributes<TypeConverterAttribute>(inherit: true).SingleOrDefault();
        return new
        {
            queryKind,
            componentType = componentType.AssemblyQualifiedName,
            converter = converter.GetType().AssemblyQualifiedName,
            converterIsBclFallback = converter.GetType() == typeof(TypeConverter),
            converterOwnedByOfficial = converter.GetType().Assembly == assembly,
            converterAttributeName = converterAttribute?.ConverterTypeName,
            declaredAttributes = componentType.GetCustomAttributesData().Select(attribute => new
            {
                type = attribute.AttributeType.AssemblyQualifiedName,
                arguments = attribute.ConstructorArguments.Select(argument => new
                {
                    type = argument.ArgumentType.AssemblyQualifiedName,
                    value = argument.Value is Type type ? type.AssemblyQualifiedName : argument.Value,
                }).ToArray(),
            }).ToArray(),
            properties = TypeDescriptor.GetProperties(instance).Cast<PropertyDescriptor>().Select(property => new
            {
                property.Name,
                propertyType = property.PropertyType.AssemblyQualifiedName,
                property.IsReadOnly,
                converter = property.Converter.GetType().AssemblyQualifiedName,
                constructorArgument = property.Attributes.OfType<ConstructorArgumentAttribute>().SingleOrDefault()?.ArgumentName,
                visibility = property.Attributes.OfType<DesignerSerializationVisibilityAttribute>().SingleOrDefault()?.Visibility.ToString(),
            }).ToArray(),
            canFromString = converter.CanConvertFrom(typeof(string)),
            canToDescriptor = converter.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)),
            state = new { type = instance.Type?.AssemblyQualifiedName, instance.TypeName },
            official = new { path, sha256 = sha, identity = assembly.FullName },
        };
    }

    private sealed class DerivedExtension : TypeExtension;
}
