using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

// Identical standalone copy lives in Coverage/Gate.cs so the gate needs no product reference.
internal static class ScopeMetadata
{
    internal sealed record Classification(string type, int token, string baseType, bool isInterface, bool isEnum, bool isAbstract, bool isSealed, int declaredMethods, string executableCoverage);
    private static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }

    internal static Classification[] Verify(MetadataReader metadata)
    {
        string TypeName(EntityHandle handle)
        {
            if (handle.IsNil) return "";
            if (handle.Kind == HandleKind.TypeReference) { var t = metadata.GetTypeReference((TypeReferenceHandle)handle); return metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name); }
            if (handle.Kind == HandleKind.TypeDefinition) { var t = metadata.GetTypeDefinition((TypeDefinitionHandle)handle); return metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name); }
            throw new InvalidDataException("Unexpected cohort metadata type handle.");
        }
        var results = new List<Classification>();
        foreach (string name in new[] { "Manipulations2D" })
        {
            string full = "System.Windows.Input.Manipulations." + name;
            var handles = metadata.TypeDefinitions.Where(h => TypeName(h) == full).ToArray();
            Require(handles.Length == 1, "Exactly one actual cohort type required: " + full);
            var handle = handles[0]; var type = metadata.GetTypeDefinition(handle);
            const bool isBase = false, isEnum = true;
            TypeAttributes flags = TypeAttributes.Public | TypeAttributes.Sealed;
            Require(type.Attributes == flags && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0,
                "Exact public sealed enum metadata flags and no interfaces/generics required: " + full);
            string baseName = TypeName(type.BaseType);
            Require(baseName == "System.Enum", "Exact cohort inheritance required: " + full);
            var methods = type.GetMethods().Select(metadata.GetMethodDefinition).ToArray();
            {
                Require(methods.Length == 0 && type.GetProperties().Count == 0 && type.GetEvents().Count == 0, "Enum zero executable classification requires no declared methods, constructors, properties or events.");
                var expected = new Dictionary<string, int>(StringComparer.Ordinal) { ["None"] = 0, ["TranslateX"] = 1, ["TranslateY"] = 2, ["Translate"] = 3, ["Scale"] = 4, ["Rotate"] = 8, ["All"] = 15 };
                var fields = type.GetFields().Select(metadata.GetFieldDefinition).ToArray();
                Require(fields.Length == 8 && fields.Select(f => metadata.GetString(f.Name)).Distinct(StringComparer.Ordinal).Count() == 8, "Exact eight enum fields required.");
                foreach (var field in fields)
                {
                    string fieldName = metadata.GetString(field.Name);
                    if (fieldName == "value__")
                    {
                        Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName)
                            && metadata.GetBlobBytes(field.Signature).AsSpan().SequenceEqual(new byte[] { 0x06, 0x08 }) && field.GetDefaultValue().IsNil, "Exact public Int32 enum storage required.");
                    }
                    else
                    {
                        Require(expected.TryGetValue(fieldName, out int value) && field.Attributes == (FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault), "Exact public enum literal required: " + fieldName);
                        var signature = metadata.GetBlobReader(field.Signature);
                        Require(signature.ReadByte() == 0x06 && signature.ReadByte() == 0x11 && signature.ReadTypeHandle() == (EntityHandle)handle && signature.RemainingBytes == 0, "Enum literal must have this exact enum type.");
                        Require(!field.GetDefaultValue().IsNil, "Enum Int32 constant required.");
                        var constant = metadata.GetConstant(field.GetDefaultValue()); byte[] blob = metadata.GetBlobBytes(constant.Value);
                        Require(constant.TypeCode == ConstantTypeCode.Int32 && blob.Length == 4 && System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(blob) == value, "Exact Int32 enum constant required: " + fieldName);
                    }
                }
                int flagsAttributes = 0;
                foreach (var attributeHandle in type.GetCustomAttributes())
                {
                    var attribute = metadata.GetCustomAttribute(attributeHandle);
                    if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
                    var ctor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                    if (TypeName(ctor.Parent) != "System.FlagsAttribute") continue;
                    Require(metadata.GetString(ctor.Name) == ".ctor" && metadata.GetBlobBytes(ctor.Signature).AsSpan().SequenceEqual(new byte[] { 0x20, 0x00, 0x01 })
                        && metadata.GetBlobBytes(attribute.Value).AsSpan().SequenceEqual(new byte[] { 0x01, 0x00, 0x00, 0x00 }), "Exact FlagsAttribute constructor/blob required.");
                    flagsAttributes++;
                }
                Require(flagsAttributes == 1, "Exactly one genuine FlagsAttribute required.");
            }
            results.Add(new(full, MetadataTokens.GetToken(handle), baseName, false, isEnum, isBase, !isBase, methods.Length,
                "N/A: metadata-proven zero executable methods; source retained; no fabricated line/branch measurement or exclusion of compiled code."));
        }
        return results.ToArray();
    }
}
