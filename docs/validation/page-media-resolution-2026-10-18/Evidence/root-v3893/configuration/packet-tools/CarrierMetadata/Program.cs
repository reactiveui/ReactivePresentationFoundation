using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] is "compare" or "compare-public" or "compare-runtime" or "compare-enum")
        {
            if (args.Length != 3) throw new ArgumentException("Use compare-public REF.json CANDIDATE.json, compare-runtime RUNTIME.json CANDIDATE.json, or compare-enum AUTHORITY.json CANDIDATE.json.");
            var leftRoot = JsonNode.Parse(File.ReadAllText(args[1]))!;
            var rightRoot = JsonNode.Parse(File.ReadAllText(args[2]))!;
            JsonNode SelectedView(JsonNode root) => args[0] switch
            {
                "compare-runtime" => new JsonObject { ["contract"] = root["contract"]!.DeepClone(), ["privateFields"] = root["privateFields"]!.DeepClone() },
                "compare-enum" => EnumView(root),
                _ => root["contract"]!.DeepClone(),
            };
            var left = SelectedView(leftRoot);
            var right = SelectedView(rightRoot);
            var equal = JsonNode.DeepEquals(left, right);
            var mutations = 0;
            foreach (var mutationPath in Leaves(left))
            {
                var changed = left.DeepClone();
                JsonNode cursor = changed;
                foreach (var part in mutationPath[..^1]) cursor = Child(cursor, part)!;
                if (cursor is JsonArray array) array[int.Parse(mutationPath[^1])] = "MUTATED";
                else cursor[mutationPath[^1]] = "MUTATED";
                if (JsonNode.DeepEquals(left, changed)) throw new InvalidOperationException("Full metadata comparator accepted a mutated leaf: " + string.Join('/', mutationPath));
                mutations++;
            }
            if (mutations == 0) throw new InvalidDataException("Empty full metadata contract.");
            var scope = args[0] switch
            {
                "compare-runtime" => "All declared public/protected metadata plus decoded private field order/type/flags/attributes",
                "compare-enum" => "Decoded enum contract/private value__ metadata plus declaration-ordered raw flags, layout, attributes, and constant blobs; image-specific tokens/RVAs/signature encodings are excluded",
                _ => "All declared public/protected metadata; exact decoded equality required, including nullable encodings",
            };
            Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, exactSelectedViewEqual = equal, rejectedLeafMutations = mutations, scope }));
            Environment.ExitCode = equal ? 0 : 1;
            return;
        }
        if (args.Length > 0 && args[0] == "control")
        {
            if (args.Length != 4) throw new ArgumentException("Use control <input.json> <output.json> <kind>.");
            var root = JsonNode.Parse(File.ReadAllText(args[1]))!;
            var controlContract = root["contract"]!;
            var method = controlContract["methods"]!.AsArray()[0]!;
            switch (args[3])
            {
                case "whitespace": break;
                case "protected": var extra = method.DeepClone(); extra["Name"] = "UnexpectedProtected"; extra["flags"] = "Family, HideBySig"; controlContract["methods"]!.AsArray().Add(extra); break;
                case "nullable": method["returns"]!["nullability"]!["read"] = "Nullable"; break;
                case "flags": method["implementation"] = "Runtime"; break;
                case "parameter": var parameterMethod = controlContract["methods"]!.AsArray().Concat(controlContract["constructors"]!.AsArray()).First(m => m!["parameters"]!.AsArray().Count > 0)!; parameterMethod["parameters"]![0]!["Name"] = "changedParameter"; break;
                case "return": method["returns"]!["type"] = "System.String"; break;
                default: throw new ArgumentException("Unknown control");
            }
            File.WriteAllText(args[2], root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        if (args.Length != 3 || args[0] != "extract") throw new ArgumentException("Use extract <assembly-path> <full-type-name>, a documented compare mode with two JSON paths, or control <input.json> <output.json> <kind>.");
        var path = Path.GetFullPath(args[1]);
        var desktop = Environment.GetEnvironmentVariable("OFFICIAL_DESKTOP_REF") ?? throw new ArgumentException("Set OFFICIAL_DESKTOP_REF to genuine ref/net10.0 directory.");
        var core = Environment.GetEnvironmentVariable("OFFICIAL_CORE_REF") ?? throw new ArgumentException("Set OFFICIAL_CORE_REF to genuine ref/net10.0 directory.");
        var directory = Path.GetDirectoryName(path)!;
        var paths = Directory.GetFiles(directory, "*.dll")
            .Concat(Directory.GetFiles(core, "*.dll"))
            .Concat(Directory.GetFiles(desktop, "*.dll"))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var type = context.LoadFromAssemblyPath(path).GetType(args[2], true)!;
        var nullable = new NullabilityInfoContext();
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
        object Nullability(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Nullability(n.ElementType), arguments = n.GenericTypeArguments.Select(Nullability).ToArray() };
        object Argument(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.FullName, value = a.Value is IEnumerable<CustomAttributeTypedArgument> array ? (object)array.Select(Argument).ToArray() : a.Value is Type t ? t.FullName : a.Value };
        object[] Attributes(IEnumerable<CustomAttributeData> data) => data.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).ThenBy(a => a.ToString(), StringComparer.Ordinal).Select(a => (object)new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(Argument).ToArray(), named = a.NamedArguments.OrderBy(n => n.MemberName, StringComparer.Ordinal).Select(n => new { n.MemberName, n.IsField, value = Argument(n.TypedValue) }).ToArray() }).ToArray();
        string TypeName(Type t) => t.IsGenericParameter ? (t.DeclaringMethod is null ? "!" : "!!") + t.GenericParameterPosition + ":" + t.Name : t.IsByRef ? TypeName(t.GetElementType()!) + "&" : t.IsPointer ? TypeName(t.GetElementType()!) + "*" : t.IsArray ? TypeName(t.GetElementType()!) + "[" + new string(',', t.GetArrayRank() - 1) + "]" : t.IsGenericType ? t.GetGenericTypeDefinition().FullName + "[" + string.Join(",", t.GetGenericArguments().Select(TypeName)) + "]" : t.FullName ?? t.Name;
        object Parameter(ParameterInfo p) => new { p.Name, p.Position, type = TypeName(p.ParameterType), flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), nullability = Nullability(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
        object Generic(Type t) => new { t.Name, t.GenericParameterPosition, flags = t.GenericParameterAttributes.ToString(), constraints = t.GetGenericParameterConstraints().Select(TypeName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(t.GetCustomAttributesData()) };
        // MetadataLoadContext does not support GetBaseDefinition. Preserve declared
        // slot metadata without claiming that it identifies the canonical base method.
        object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), convention = m.CallingConvention.ToString(), virtualSlot = new { isVirtual = m.IsVirtual, isNewSlot = (m.Attributes & MethodAttributes.NewSlot) != 0, isFinal = m.IsFinal, isAbstract = m.IsAbstract }, attributes = Attributes(m.GetCustomAttributesData()), generics = m is MethodInfo genericMethod ? genericMethod.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), parameters = m.GetParameters().Select(Parameter).ToArray(), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
        var privateFields = type.GetFields(flags).Where(f => !(f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly)).OrderBy(f => f.MetadataToken).Select(f => new
        {
            f.Name,
            type = TypeName(f.FieldType),
            flags = (int)f.Attributes,
            attributes = Attributes(f.GetCustomAttributesData()),
            requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(),
            optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(),
        }).ToArray();
        var contract = new {
            name = type.FullName, assembly = type.Assembly.GetName().Name, flags = type.Attributes.ToString(), baseType = type.BaseType is null ? null : TypeName(type.BaseType), attributes = Attributes(type.GetCustomAttributesData()), generics = type.GetGenericArguments().Select(Generic).ToArray(), interfaces = type.GetInterfaces().Select(TypeName).Order(StringComparer.Ordinal).ToArray(),
            constructors = type.GetConstructors(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            methods = type.GetMethods(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            fields = type.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = TypeName(f.FieldType), flags = f.Attributes.ToString(), attributes = Attributes(f.GetCustomAttributesData()), requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), constant = f.IsLiteral ? f.GetRawConstantValue()?.ToString() : null, nullability = Nullability(nullable.Create(f)) }).ToArray(),
            properties = type.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = TypeName(p.PropertyType), flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), accessors = p.GetAccessors(true).Where(Visible).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method).ToArray(), indexes = p.GetIndexParameters().Select(Parameter).ToArray(), nullability = Nullability(nullable.Create(p)) }).ToArray(),
            events = type.GetEvents(flags).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Visible(m))).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType is null ? null : TypeName(e.EventHandlerType), flags = e.Attributes.ToString(), attributes = Attributes(e.GetCustomAttributesData()), accessors = new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Where(m => m is not null && Visible(m)).Select(m => Method(m!)).ToArray() }).ToArray(),
            nestedTypes = type.GetNestedTypes(flags).Where(t => t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem).OrderBy(t => t.FullName, StringComparer.Ordinal).Select(t => new { name = t.FullName, flags = t.Attributes.ToString(), baseType = t.BaseType is null ? null : TypeName(t.BaseType), attributes = Attributes(t.GetCustomAttributesData()) }).ToArray()
        };
        var rawMetadata = ReadRaw(path, args[2]);
        Console.WriteLine(JsonSerializer.Serialize(new { source = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), identity = type.Assembly.GetName().FullName, mvid = type.Module.ModuleVersionId, extractionLimitations = new[] { "Canonical base-definition identity is unavailable: MetadataLoadContext does not support MethodInfo.GetBaseDefinition. Declared virtual/newslot/final/abstract flags are retained in the contract.", "Raw ECMA-335 rows and blobs are retained separately; exact semantic comparisons use the decoded contract because coded-index bytes are image-specific." }, contract, privateFields, rawMetadata }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static object ReadRaw(string path, string fullTypeName)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var selected = reader.TypeDefinitions.Select(handle => (Handle: handle, Type: reader.GetTypeDefinition(handle)))
            .Where(row => reader.GetString(row.Type.Namespace) + "." + reader.GetString(row.Type.Name) == fullTypeName).ToArray();
        if (selected.Length != 1) throw new InvalidDataException("Expected exactly one selected TypeDef.");
        var type = selected[0];
        object[] CustomAttributes(EntityHandle parent) => reader.GetCustomAttributes(parent).Select(handle =>
        {
            var value = reader.GetCustomAttribute(handle);
            return (object)new { token = MetadataTokens.GetToken(handle), constructorToken = MetadataTokens.GetToken(value.Constructor), valueBlob = Convert.ToHexString(reader.GetBlobBytes(value.Value)) };
        }).ToArray();
        object? Constant(ConstantHandle handle)
        {
            if (handle.IsNil) return null;
            var value = reader.GetConstant(handle);
            return new { token = MetadataTokens.GetToken(handle), typeCode = (int)value.TypeCode, valueBlob = Convert.ToHexString(reader.GetBlobBytes(value.Value)) };
        }
        var fields = type.Type.GetFields().Select(handle =>
        {
            var value = reader.GetFieldDefinition(handle);
            return new { token = MetadataTokens.GetToken(handle), name = reader.GetString(value.Name), flags = (int)value.Attributes, signatureBlob = Convert.ToHexString(reader.GetBlobBytes(value.Signature)), constant = Constant(value.GetDefaultValue()), customAttributes = CustomAttributes(handle) };
        }).ToArray();
        var methods = type.Type.GetMethods().Select(handle =>
        {
            var value = reader.GetMethodDefinition(handle);
            var parameters = value.GetParameters().Select(parameterHandle =>
            {
                var parameter = reader.GetParameter(parameterHandle);
                return new { token = MetadataTokens.GetToken(parameterHandle), sequence = parameter.SequenceNumber, name = reader.GetString(parameter.Name), flags = (int)parameter.Attributes, constant = Constant(parameter.GetDefaultValue()), customAttributes = CustomAttributes(parameterHandle) };
            }).ToArray();
            return new { token = MetadataTokens.GetToken(handle), name = reader.GetString(value.Name), flags = (int)value.Attributes, implementationFlags = (int)value.ImplAttributes, relativeVirtualAddress = value.RelativeVirtualAddress, signatureBlob = Convert.ToHexString(reader.GetBlobBytes(value.Signature)), parameters, customAttributes = CustomAttributes(handle) };
        }).ToArray();
        var properties = type.Type.GetProperties().Select(handle =>
        {
            var value = reader.GetPropertyDefinition(handle);
            var accessors = value.GetAccessors();
            return new { token = MetadataTokens.GetToken(handle), name = reader.GetString(value.Name), flags = (int)value.Attributes, signatureBlob = Convert.ToHexString(reader.GetBlobBytes(value.Signature)), getterToken = accessors.Getter.IsNil ? 0 : MetadataTokens.GetToken(accessors.Getter), setterToken = accessors.Setter.IsNil ? 0 : MetadataTokens.GetToken(accessors.Setter), otherTokens = accessors.Others.Select(other => MetadataTokens.GetToken(other)).ToArray(), customAttributes = CustomAttributes(handle) };
        }).ToArray();
        var events = type.Type.GetEvents().Select(handle =>
        {
            var value = reader.GetEventDefinition(handle);
            return new { token = MetadataTokens.GetToken(handle), name = reader.GetString(value.Name), flags = (int)value.Attributes, eventTypeToken = MetadataTokens.GetToken(value.Type), customAttributes = CustomAttributes(handle) };
        }).ToArray();
        var interfaces = type.Type.GetInterfaceImplementations().Select(handle =>
        {
            var value = reader.GetInterfaceImplementation(handle);
            return new { token = MetadataTokens.GetToken(handle), interfaceToken = MetadataTokens.GetToken(value.Interface), customAttributes = CustomAttributes(handle) };
        }).ToArray();
        var methodImplementations = type.Type.GetMethodImplementations().Select(handle =>
        {
            var value = reader.GetMethodImplementation(handle);
            return new { token = MetadataTokens.GetToken(handle), declarationToken = MetadataTokens.GetToken(value.MethodDeclaration), bodyToken = MetadataTokens.GetToken(value.MethodBody) };
        }).ToArray();
        var layout = type.Type.GetLayout();
        return new
        {
            typeToken = MetadataTokens.GetToken(type.Handle),
            @namespace = reader.GetString(type.Type.Namespace),
            name = reader.GetString(type.Type.Name),
            flags = (int)type.Type.Attributes,
            baseTypeToken = type.Type.BaseType.IsNil ? 0 : MetadataTokens.GetToken(type.Type.BaseType),
            layout = layout.IsDefault ? null : new { layout.PackingSize, layout.Size },
            customAttributes = CustomAttributes(type.Handle),
            interfaces,
            fields,
            methods,
            properties,
            events,
            methodImplementations,
        };
    }

    private static void Normalize(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj["attributes"] is JsonArray attributes)
                for (var i = attributes.Count - 1; i >= 0; i--)
                    if (attributes[i]?["type"]?.GetValue<string>() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute") attributes.RemoveAt(i);
            foreach (var pair in obj) if (pair.Value is not null) Normalize(pair.Value);
        }
        else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
    }

    private static JsonNode EnumView(JsonNode root)
    {
        var raw = root["rawMetadata"]!.DeepClone();
        StripImageSpecificRawValues(raw);
        return new JsonObject
        {
            ["contract"] = root["contract"]!.DeepClone(),
            ["privateFields"] = root["privateFields"]!.DeepClone(),
            ["rawMetadata"] = raw,
        };
    }

    private static void StripImageSpecificRawValues(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var name in new[]
            {
                "token", "typeToken", "baseTypeToken", "constructorToken", "eventTypeToken",
                "getterToken", "setterToken", "otherTokens", "interfaceToken", "declarationToken",
                "bodyToken", "relativeVirtualAddress", "signatureBlob",
            })
            {
                obj.Remove(name);
            }
            foreach (var pair in obj.ToArray()) if (pair.Value is not null) StripImageSpecificRawValues(pair.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array) if (child is not null) StripImageSpecificRawValues(child);
        }
    }

    private static IEnumerable<string[]> Leaves(JsonNode? node)
    {
        if (node is JsonObject obj)
            foreach (var pair in obj)
            foreach (var suffix in Leaves(pair.Value)) yield return [pair.Key, ..suffix];
        else if (node is JsonArray array)
            for (var i = 0; i < array.Count; i++)
            foreach (var suffix in Leaves(array[i])) yield return [i.ToString(), ..suffix];
        else yield return [];
    }

    private static JsonNode? Child(JsonNode node, string part) => node is JsonArray array ? array[int.Parse(part)] : node[part];
}
