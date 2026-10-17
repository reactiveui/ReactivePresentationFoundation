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
        foreach (string name in new[] { "ManipulationParameters2D", "ManipulationPivot2D", "Manipulations2D" })
        {
            string full = "System.Windows.Input.Manipulations." + name;
            var handles = metadata.TypeDefinitions.Where(h => TypeName(h) == full).ToArray();
            Require(handles.Length == 1, "Exactly one actual cohort type required: " + full);
            var handle = handles[0]; var type = metadata.GetTypeDefinition(handle);
            bool isBase = name == "ManipulationParameters2D", isEnum = name == "Manipulations2D";
            TypeAttributes flags = TypeAttributes.Public | (isBase ? TypeAttributes.Abstract : TypeAttributes.Sealed) | (isEnum ? 0 : TypeAttributes.BeforeFieldInit);
            Require(type.Attributes == flags && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0,
                "Exact public abstract base / sealed pivot / enum metadata flags and no interfaces/generics required: " + full);
            string baseName = TypeName(type.BaseType);
            Require(baseName == (isBase ? "System.Object" : isEnum ? "System.Enum" : "System.Windows.Input.Manipulations.ManipulationParameters2D"), "Exact cohort inheritance required: " + full);
            var methods = type.GetMethods().Select(metadata.GetMethodDefinition).ToArray();
            if (isEnum)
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
            else
            {
                var constructors = methods.Where(m => metadata.GetString(m.Name) == ".ctor").ToArray();
                Require(constructors.Length == 1 && (constructors[0].Attributes & MethodAttributes.MemberAccessMask) == (isBase ? MethodAttributes.Assembly : MethodAttributes.Public)
                    && constructors[0].RelativeVirtualAddress != 0 && metadata.GetBlobBytes(constructors[0].Signature).AsSpan().SequenceEqual(new byte[] { 0x20, 0x00, 0x01 }), "Exact executable parameterless internal base / public pivot constructor required.");
                if (isBase) Require(methods.Length == 1 && type.GetProperties().Count == 0 && type.GetEvents().Count == 0 && type.GetFields().Count == 0, "Isolated base contains only its executable internal constructor.");
                else
                {
                    Require(methods.All(m => (m.Attributes & MethodAttributes.MemberAccessMask) is not (MethodAttributes.Family or MethodAttributes.FamANDAssem or MethodAttributes.FamORAssem))
                        && type.GetFields().Select(metadata.GetFieldDefinition).All(f => (f.Attributes & FieldAttributes.FieldAccessMask) is not (FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamANDAssem or FieldAttributes.FamORAssem)), "No additional public/protected pivot fields or protected methods permitted.");
                    var visible = methods.Where(m => (m.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public).ToArray();
                    string[] expected = [".ctor", "get_Radius", "get_X", "get_Y", "set_Radius", "set_X", "set_Y"];
                    Require(visible.Select(m => metadata.GetString(m.Name)).Order(StringComparer.Ordinal).SequenceEqual(expected), "Exact seven public pivot methods required.");
                    foreach (var method in visible.Where(m => metadata.GetString(m.Name) != ".ctor"))
                    {
                        string methodName = metadata.GetString(method.Name);
                        Require(method.RelativeVirtualAddress != 0 && (method.Attributes & (MethodAttributes.Static | MethodAttributes.Abstract)) == 0
                            && metadata.GetBlobBytes(method.Signature).AsSpan().SequenceEqual(methodName.StartsWith("get_", StringComparison.Ordinal) ? new byte[] { 0x20, 0x00, 0x0c } : new byte[] { 0x20, 0x01, 0x01, 0x0c }), "Exact executable public Single getter/setter required: " + methodName);
                    }
                    var properties = type.GetProperties().Select(metadata.GetPropertyDefinition).ToArray();
                    Require(properties.Select(p => metadata.GetString(p.Name)).Order(StringComparer.Ordinal).SequenceEqual(new[] { "Radius", "X", "Y" }) && type.GetEvents().Count == 0, "Exact three pivot properties and no events required.");
                    foreach (var property in properties)
                    {
                        var access = property.GetAccessors(); string propertyName = metadata.GetString(property.Name);
                        Require(metadata.GetBlobBytes(property.Signature).AsSpan().SequenceEqual(new byte[] { 0x28, 0x00, 0x0c }) && !access.Getter.IsNil && !access.Setter.IsNil && access.Others.Length == 0
                            && metadata.GetString(metadata.GetMethodDefinition(access.Getter).Name) == "get_" + propertyName && metadata.GetString(metadata.GetMethodDefinition(access.Setter).Name) == "set_" + propertyName, "Exact paired public pivot property accessors required.");
                    }
                }
            }
            results.Add(new(full, MetadataTokens.GetToken(handle), baseName, false, isEnum, isBase, !isBase, methods.Length,
                isEnum ? "N/A: metadata-proven zero executable methods; source retained; no fabricated line/branch measurement or exclusion of compiled code."
                    : "Every executable method in the complete NEW owner enforced, including internal base constructor and private validation helpers."));
        }
        return results.ToArray();
    }
}
