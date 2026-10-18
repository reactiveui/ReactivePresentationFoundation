using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    // Pinned retained Microsoft.NETCore.App.Ref 10.0.13 package, not a runtime search path.
    private const string CorePackageSha256 = "328d34a9376870ce0cb6215e14d2a01a2ce42be6e5603b0ebad901128f903eec";
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 3 && args[0] == "compare")
            {
                var left = ReadContract(args[1]);
                var right = ReadContract(args[2]);
                bool equal = JsonNode.DeepEquals(left, right);
                Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, rawEqual = equal,
                    scope = "Exact complete contract JSON equality; no attribute, COM, assembly identity, or field normalization" }, Json));
                return equal ? 0 : 1;
            }
            if ((args.Length != 5 && args.Length != 6) || args[0] != "extract" ||
                (args.Length == 6 && args[5] != "--enum-only-assembly"))
                throw new ArgumentException("extract <owner.dll> <expected-sha256> <full-type-name> <core-ref-dir> [--enum-only-assembly] | compare <left.json> <right.json>");

            string ownerPath = Path.GetFullPath(args[1]);
            string expected = args[2];
            Require(expected.Length == 64 && expected.All(Uri.IsHexDigit), "Expected owner SHA-256 must contain exactly 64 hexadecimal digits.");
            byte[] ownerBytes = File.ReadAllBytes(ownerPath);
            string ownerHash = Hash(ownerBytes);
            Require(string.Equals(ownerHash, expected, StringComparison.OrdinalIgnoreCase), "Owner SHA-256 mismatch.");
            string coreDirectory = Path.GetFullPath(args[4]);
            var coreImages = ReadPinnedCore(coreDirectory);
            using var ownerPe = new PEReader(new MemoryStream(ownerBytes, writable: false));
            Require(ownerPe.HasMetadata, "Owner has no CLI metadata.");
            var reader = ownerPe.GetMetadataReader();
            Require(reader.IsAssembly, "Owner is not an assembly.");
            string ownerName = reader.GetString(reader.GetAssemblyDefinition().Name);
            Require(!coreImages.ContainsKey(ownerName) || ownerName == "WindowsBase", "Owner may not replace a pinned BCL assembly.");
            // Core.Ref contains a WindowsBase facade; the explicitly SHA-pinned desktop/product owner takes precedence.
            if (ownerName == "WindowsBase") coreImages.Remove(ownerName);
            coreImages.Add(ownerName, ownerBytes);
            using var context = new MetadataLoadContext(new ImageResolver(coreImages), "System.Runtime");
            var assembly = context.LoadFromByteArray(ownerBytes);
            var type = assembly.GetType(args[3], throwOnError: true)!;
            Require(type.Assembly == assembly, "Type must be defined in the pinned owner, not forwarded.");
            var int32 = context.LoadFromAssemblyName("System.Runtime").GetType("System.Int32", true)!;
            AssertEnum(type, int32);
            var handle = MetadataTokens.TypeDefinitionHandle(type.MetadataToken & 0x00ffffff);
            var rawType = reader.GetTypeDefinition(handle);
            Require(rawType.GetMethods().Count == 0, "Enum declares methods or executable bodies.");
            Require(rawType.GetProperties().Count == 0 && rawType.GetEvents().Count == 0 &&
                rawType.GetGenericParameters().Count == 0 && !rawType.GetNestedTypes().Any(), "Enum has unexpected members.");
            var fields = type.GetFields(Declared).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
            Require(fields.Length == rawType.GetFields().Count, "Reflection and PE enum field counts differ.");
            Require(fields.Count(f => f.Name == "value__" && !f.IsStatic && f.FieldType == int32) == 1,
                "Enum must have precisely one Int32 value__ backing field.");
            Require(fields.All(f => f.Name == "value__" || f.IsPublic && f.IsStatic && f.IsLiteral && f.FieldType == type && f.GetRawConstantValue() is int),
                "Unexpected enum field shape or non-Int32 literal.");

            bool enumOnlyAssembly = args.Length == 6;
            int checkedTypes = 0;
            if (enumOnlyAssembly)
            {
                foreach (var candidate in assembly.GetTypes())
                {
                    AssertEnum(candidate, int32);
                    Require(candidate.GetMethods(Declared).Length == 0 && candidate.GetConstructors(Declared).Length == 0 && candidate.TypeInitializer is null,
                        "Candidate enum declares executable members: " + candidate.FullName);
                    checkedTypes++;
                }
                Require(reader.MethodDefinitions.Count == 0, "Candidate assembly contains method definitions, including module initializers.");
                Require(reader.TypeDefinitions.Count == checkedTypes + 1, "Candidate contains an unexpected metadata-only hidden type.");
            }

            object Identity(AssemblyName a) => new { name = a.Name, fullName = a.FullName, version = a.Version?.ToString(),
                culture = a.CultureName ?? "", publicKey = Hex(a.GetPublicKey() ?? []), publicKeyToken = Hex(a.GetPublicKeyToken() ?? []),
                flags = a.Flags.ToString(), contentType = a.ContentType.ToString() };
            object Argument(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.AssemblyQualifiedName,
                value = a.Value is IEnumerable<CustomAttributeTypedArgument> array ? (object)array.Select(Argument).ToArray() :
                    a.Value is Type t ? t.AssemblyQualifiedName : a.Value };
            object[] Attributes(IEnumerable<CustomAttributeData> attributes) => attributes.Select(a => new
            {
                type = a.AttributeType.AssemblyQualifiedName, constructor = a.Constructor.ToString(),
                arguments = a.ConstructorArguments.Select(Argument).ToArray(),
                named = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, value = Argument(n.TypedValue) }).ToArray()
            }).OrderBy(a => a.type, StringComparer.Ordinal).ThenBy(a => JsonSerializer.Serialize(a), StringComparer.Ordinal).Cast<object>().ToArray();
            object[] RawAttributes(CustomAttributeHandleCollection attributes) => attributes.Select(h =>
            {
                var a = reader.GetCustomAttribute(h);
                var (attributeType, constructorName) = AttributeConstructor(reader, a.Constructor);
                return new { type = attributeType, constructor = constructorName, blob = Hex(reader.GetBlobBytes(a.Value)) };
            }).OrderBy(a => a.type, StringComparer.Ordinal).ThenBy(a => a.constructor, StringComparer.Ordinal).ThenBy(a => a.blob, StringComparer.Ordinal).Cast<object>().ToArray();

            var contract = new
            {
                name = type.FullName, assembly = Identity(assembly.GetName()), flags = type.Attributes.ToString(),
                baseType = type.BaseType!.AssemblyQualifiedName, underlyingType = Enum.GetUnderlyingType(type).AssemblyQualifiedName,
                attributes = Attributes(type.GetCustomAttributesData()), rawAttributes = RawAttributes(rawType.GetCustomAttributes()),
                generics = type.GetGenericArguments().Select(t => t.AssemblyQualifiedName).ToArray(),
                interfaces = type.GetInterfaces().Select(t => t.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray(),
                declaredMethodCount = rawType.GetMethods().Count,
                fields = fields.Select(f =>
                {
                    var rawField = reader.GetFieldDefinition(MetadataTokens.FieldDefinitionHandle(f.MetadataToken & 0x00ffffff));
                    var constantHandle = rawField.GetDefaultValue();
                    var constant = constantHandle.IsNil ? (Constant?)null : reader.GetConstant(constantHandle);
                    return new { f.Name, type = f.FieldType.AssemblyQualifiedName, flags = f.Attributes.ToString(),
                        attributes = Attributes(f.GetCustomAttributesData()), rawAttributes = RawAttributes(rawField.GetCustomAttributes()),
                        requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.AssemblyQualifiedName).ToArray(),
                        optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.AssemblyQualifiedName).ToArray(),
                        constant = f.IsLiteral ? Convert.ToString(f.GetRawConstantValue(), CultureInfo.InvariantCulture) : null,
                        constantType = constant?.TypeCode.ToString(), constantBlob = constant is null ? null : Hex(reader.GetBlobBytes(constant.Value.Value)) };
                }).ToArray()
            };
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                source = ownerPath, sha256 = ownerHash, mvid = assembly.ManifestModule.ModuleVersionId,
                coreReference = new { directory = coreDirectory, version = "10.0.13", packageSha256 = CorePackageSha256 },
                proof = new { metadataOnly = true, resolver = "Pinned owner bytes and verified Core.Ref 10.0.13 bytes only",
                    enumUnderlyingInt32 = true, enumDeclaredMethods = rawType.GetMethods().Count, enumExecutableBodies = 0,
                    enumPeFields = rawType.GetFields().Count, enumOnlyAssembly, checkedAssemblyEnumTypes = checkedTypes,
                    assemblyPeTypes = reader.TypeDefinitions.Count, assemblyPeMethodDefinitions = reader.MethodDefinitions.Count,
                    assemblyPeExecutableBodies = reader.MethodDefinitions.Count(h => reader.GetMethodDefinition(h).RelativeVirtualAddress != 0) },
                contract
            }, Json));
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.GetType().Name + ": " + e.Message);
            return 2;
        }
    }

    private static void AssertEnum(Type type, Type int32)
    {
        Require(type.IsEnum && type.BaseType?.FullName == "System.Enum" && Enum.GetUnderlyingType(type) == int32,
            "Expected an owner-defined Int32 enum: " + type.FullName);
    }

    private static (string Type, string Name) AttributeConstructor(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            return (MetadataTypeName(reader, member.Parent), reader.GetString(member.Name));
        }
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
            return (MetadataTypeName(reader, method.GetDeclaringType()), reader.GetString(method.Name));
        }
        throw new InvalidDataException("Unexpected attribute constructor handle: " + handle.Kind);
    }

    private static string MetadataTypeName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference((TypeReferenceHandle)handle);
            string prefix = type.ResolutionScope.Kind == HandleKind.TypeReference
                ? MetadataTypeName(reader, type.ResolutionScope) + "+" : reader.GetString(type.Namespace);
            return prefix.Length == 0 || prefix.EndsWith('+') ? prefix + reader.GetString(type.Name) : prefix + "." + reader.GetString(type.Name);
        }
        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
            string prefix = !type.GetDeclaringType().IsNil
                ? MetadataTypeName(reader, type.GetDeclaringType()) + "+" : reader.GetString(type.Namespace);
            return prefix.Length == 0 || prefix.EndsWith('+') ? prefix + reader.GetString(type.Name) : prefix + "." + reader.GetString(type.Name);
        }
        throw new InvalidDataException("Unexpected attribute type handle: " + handle.Kind);
    }

    private static Dictionary<string, byte[]> ReadPinnedCore(string directory)
    {
        // Verify every resolver image against a SHA-256-pinned official package; no sibling DLL fallback.
        Require(Path.GetFileName(directory) == "net10.0" && Path.GetFileName(Path.GetDirectoryName(directory)) == "ref",
            "Core reference directory must be the 10.0.13 package ref/net10.0 directory.");
        string packageRoot = Path.GetDirectoryName(Path.GetDirectoryName(directory))!;
        byte[] package = File.ReadAllBytes(Path.Combine(packageRoot, "microsoft.netcore.app.ref.10.0.13.nupkg"));
        Require(Hash(package) == CorePackageSha256, "Official Core.Ref 10.0.13 package SHA-256 mismatch.");
        using var archive = new ZipArchive(new MemoryStream(package, writable: false), ZipArchiveMode.Read);
        var images = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.GetFiles(directory, "*.dll"))
        {
            string file = Path.GetFileName(path);
            var entry = archive.GetEntry("ref/net10.0/" + file) ?? throw new InvalidDataException("Unpinned BCL file: " + file);
            using var stream = entry.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            byte[] image = File.ReadAllBytes(path);
            Require(Hash(image) == Hash(buffer.ToArray()), "BCL reference hash mismatch: " + file);
            images.Add(Path.GetFileNameWithoutExtension(file), image);
        }
        Require(images.ContainsKey("System.Runtime"), "System.Runtime reference is missing.");
        return images;
    }

    private static JsonNode ReadContract(string path)
    {
        var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new InvalidDataException("Expected extraction JSON object.");
        return root["contract"] as JsonObject ?? throw new InvalidDataException("Missing contract object.");
    }

    private static string Hash(byte[] bytes) => Hex(SHA256.HashData(bytes));
    private static string Hex(byte[] bytes) => Convert.ToHexStringLower(bytes);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    private sealed class ImageResolver(Dictionary<string, byte[]> images) : MetadataAssemblyResolver
    {
        public override Assembly? Resolve(MetadataLoadContext context, AssemblyName assemblyName) =>
            assemblyName.Name is not null && images.TryGetValue(assemblyName.Name, out var bytes)
                ? context.LoadFromByteArray(bytes)
                : throw new FileNotFoundException("Dependency outside pinned owner and Core.Ref 10.0.13: " + assemblyName.FullName);
    }
}
