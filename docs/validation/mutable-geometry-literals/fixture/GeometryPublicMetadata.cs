using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

internal static class GeometryPublicMetadata
{
    internal static object Read(string path)
    {
        const string PinnedSHA256 = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8";
        using var stream = File.OpenRead(path);
        var sha = Convert.ToHexStringLower(SHA256.HashData(stream));
        if (sha != PinnedSHA256) throw new InvalidDataException("Expected pinned WPF10.0.13 PresentationFramework reference SHA256.");
        stream.Position = 0;
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        if (!reader.IsAssembly || reader.GetString(reader.GetAssemblyDefinition().Name) != "PresentationFramework"
            || !reader.GetAssemblyDefinition().GetCustomAttributes().Any(h => AttributeName(reader, reader.GetCustomAttribute(h)) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
            throw new InvalidDataException("ReferenceAssemblyAttribute required; no implementation images allowed.");
        var types = new List<object>();
        foreach (var handle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(handle);
            var name = reader.GetString(type.Name);
            if (reader.GetString(type.Namespace) != "System.Windows" || name is not ("Thickness" or "CornerRadius" or "ThicknessConverter" or "CornerRadiusConverter")) continue;
            if ((type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public) throw new InvalidDataException("Expected public TypeDef.");
            var layout = type.GetLayout();
            var attributes = type.GetCustomAttributes().Select(h =>
            {
                var attribute = reader.GetCustomAttribute(h);
                var attributeName = AttributeName(reader, attribute);
                string? converterType = null;
                if (attributeName == "System.ComponentModel.TypeConverterAttribute")
                {
                    var blob = reader.GetBlobReader(attribute.Value);
                    if (blob.ReadUInt16() != 1) throw new InvalidDataException("Invalid attribute prolog.");
                    converterType = blob.ReadSerializedString();
                }
                return new { type = attributeName, rawBlobHex = Convert.ToHexString(reader.GetBlobBytes(attribute.Value)), converterType };
            }).ToArray();
            var fields = new List<object>();
            foreach (var fieldHandle in type.GetFields())
            {
                var field = reader.GetFieldDefinition(fieldHandle);
                if ((field.Attributes & FieldAttributes.FieldAccessMask) is not (FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem)) continue;
                fields.Add(new { name = reader.GetString(field.Name), flags = field.Attributes.ToString(), signatureBlobHex = Convert.ToHexString(reader.GetBlobBytes(field.Signature)) });
            }
            types.Add(new { fullName = "System.Windows." + name, flags = type.Attributes.ToString(), layoutPackingSize = layout.PackingSize, layoutExplicitSize = layout.Size, typeAttributes = attributes, accessibleFields = fields });
        }
        return new { path = Path.GetFullPath(path), sha256 = sha, referenceAssemblyOnly = true, implementationBodiesRead = false, privateFieldNamesOrSignaturesRead = false, types };
    }
    private static string AttributeName(MetadataReader reader, CustomAttribute attribute)
    {
        var parent = attribute.Constructor.Kind == HandleKind.MemberReference
            ? reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent
            : reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType();
        return parent.Kind switch
        {
            HandleKind.TypeReference => Qualified(reader, reader.GetTypeReference((TypeReferenceHandle)parent)),
            HandleKind.TypeDefinition => Qualified(reader, reader.GetTypeDefinition((TypeDefinitionHandle)parent)),
            _ => parent.Kind.ToString(),
        };
    }
    private static string Qualified(MetadataReader reader, TypeReference type) => reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    private static string Qualified(MetadataReader reader, TypeDefinition type) => reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
}
