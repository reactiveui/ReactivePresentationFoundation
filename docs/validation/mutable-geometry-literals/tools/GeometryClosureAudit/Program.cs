using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class GeometryClosureAudit
{
    private static int Main(string[] args)
    {
        if (args.Length is < 2 or > 3) throw new ArgumentException("Pass a runtime directory, a new JSON output file, and optionally --references-only.");
        var referencesOnly = args.Length == 3 && args[2] == "--references-only";
        if (File.Exists(args[1])) throw new IOException("Audit output already exists.");
        var provider = new SignatureNames();
        var files = new List<object>();
        var setterDeclarations = new List<object>();
        var selectedReferences = new List<object>();
        var invalidDeclarations = 0;
        var obsoleteSetterReferences = 0;
        var additiveDeconstructReferences = 0;
        var additiveDeconstructDeclarations = new List<object>();
        var obsoleteUnsetReferences = 0;
        var declarationCount = 0;
        string? sentinel = null;
        foreach (var path in Directory.EnumerateFiles(args[0], "*.dll").Order(StringComparer.Ordinal))
        {
            using var stream = File.OpenRead(path);
            var sha256 = Convert.ToHexStringLower(SHA256.HashData(stream));
            stream.Position = 0;
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata) { files.Add(new { path, sha256, metadata = false }); continue; }
            var reader = pe.GetMetadataReader();
            var assembly = reader.GetAssemblyDefinition();
            files.Add(new { path, sha256, metadata = true, assembly = reader.GetString(assembly.Name), memberReferenceRows = reader.MemberReferences.Count });
            foreach (var handle in reader.MemberReferences)
            {
                var member = reader.GetMemberReference(handle);
                var name = reader.GetString(member.Name);
                if (name == "get_UnsetValue") obsoleteUnsetReferences++;
                if (member.GetKind() != MemberReferenceKind.Method) continue;
                var owner = Owner(reader, member.Parent);
                if (!IsGeometry(owner) || (!name.StartsWith("set_", StringComparison.Ordinal) && name != "Deconstruct")) continue;
                var signature = member.DecodeMethodSignature(provider, (object?)null);
                var obsoleteInit = signature.ReturnType.Contains("modreq(System.Runtime.CompilerServices.IsExternalInit)", StringComparison.Ordinal);
                if (obsoleteInit) obsoleteSetterReferences++;
                if (name == "Deconstruct") additiveDeconstructReferences++;
                selectedReferences.Add(new { path, sha256, owner, name, signature.Header.IsInstance, signature.ReturnType, parameters = signature.ParameterTypes.ToArray(), obsoleteInit, additiveRpfExtension = name == "Deconstruct" });
            }
            if (reader.GetString(assembly.Name) != "RPF.WindowsBase") continue;
            foreach (var typeHandle in reader.TypeDefinitions)
            {
                var type = reader.GetTypeDefinition(typeHandle);
                var owner = Names.DefinitionName(reader, typeHandle);
                if (owner == "System.Windows.DependencyProperty")
                {
                    foreach (var fieldHandle in type.GetFields())
                    {
                        var field = reader.GetFieldDefinition(fieldHandle);
                        if (reader.GetString(field.Name) == "UnsetValue") sentinel = field.Attributes.ToString();
                    }
                }
                if (!IsGeometry(owner)) continue;
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = reader.GetMethodDefinition(methodHandle);
                    var name = reader.GetString(method.Name);
                    if (name == "Deconstruct" && (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public)
                    {
                        var extension = method.DecodeSignature(provider, (object?)null);
                        var parameters = method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber > 0)
                            .Select(p => new { name = reader.GetString(p.Name), attributes = p.Attributes.ToString() }).ToArray();
                        additiveDeconstructDeclarations.Add(new { path, sha256, owner, name, extension.ReturnType, parameterTypes = extension.ParameterTypes.ToArray(), parameters });
                    }
                    if (!name.StartsWith("set_", StringComparison.Ordinal) || (method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
                    declarationCount++;
                    var signature = method.DecodeSignature(provider, (object?)null);
                    var ordinary = signature.ReturnType == "System.Void" && signature.ParameterTypes.SequenceEqual(["System.Double"]) && signature.Header.IsInstance;
                    if (!ordinary) invalidDeclarations++;
                    setterDeclarations.Add(new { path, sha256, owner, name, signature.ReturnType, parameters = signature.ParameterTypes.ToArray(), ordinary });
                }
            }
        }
        var accepted = (referencesOnly || (declarationCount == 8 && additiveDeconstructDeclarations.Count == 2 && sentinel == "Public, Static, InitOnly"))
            && invalidDeclarations == 0 && obsoleteSetterReferences == 0 && obsoleteUnsetReferences == 0;
        File.WriteAllText(args[1], JsonSerializer.Serialize(new
        {
            scope = "Metadata declarations/MemberRef signature profile only; no method bodies read. Runtime resolution classification is separate.",
            directory = Path.GetFullPath(args[0]), referencesOnly, accepted, sentinel, declarationCount, invalidDeclarations, obsoleteSetterReferences, additiveDeconstructReferences,
            obsoleteUnsetReferences, setterDeclarations, additiveDeconstructDeclarations, selectedReferences, files,
        }, new JsonSerializerOptions { WriteIndented = true }));
        return accepted ? 0 : 1;
    }

    private static bool IsGeometry(string name) => name is "System.Windows.Thickness" or "System.Windows.CornerRadius";
    private static string Owner(MetadataReader reader, EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => Names.DefinitionName(reader, (TypeDefinitionHandle)handle),
        HandleKind.TypeReference => Names.ReferenceName(reader, (TypeReferenceHandle)handle),
        _ => handle.Kind.ToString(),
    };
}
