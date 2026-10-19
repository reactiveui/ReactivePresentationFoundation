using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 3 && args[0] == "compare")
            {
                var left = JsonNode.Parse(File.ReadAllText(args[1]))?["selectedMemberReferences"]
                    ?? throw new InvalidDataException("The authority extraction has no selectedMemberReferences.");
                var right = JsonNode.Parse(File.ReadAllText(args[2]))?["selectedMemberReferences"]
                    ?? throw new InvalidDataException("The candidate extraction has no selectedMemberReferences.");
                var equal = JsonNode.DeepEquals(left, right);
                var rejectedMutations = 0;
                foreach (var path in Leaves(left))
                {
                    var changed = left.DeepClone();
                    JsonNode cursor = changed;
                    foreach (var part in path[..^1]) cursor = Child(cursor, part)!;
                    if (cursor is JsonArray array) array[int.Parse(path[^1])] = "MUTATED";
                    else cursor[path[^1]] = "MUTATED";
                    if (JsonNode.DeepEquals(left, changed)) throw new InvalidDataException("A selected MemberRef mutation was accepted.");
                    rejectedMutations++;
                }
                if (rejectedMutations == 0) throw new InvalidDataException("The selected MemberRef contract is empty.");
                Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, exactSelectedMemberReferencesEqual = equal, rejectedMutations }));
                return equal ? 0 : 1;
            }

            if (args.Length != 2 || args[0] != "extract")
            {
                throw new ArgumentException("Use extract <caller.dll> or compare <official.json> <candidate.json>.");
            }

            var path = Path.GetFullPath(args[1]);
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            var reader = pe.GetMetadataReader();
            if (!reader.IsAssembly) throw new InvalidDataException("Caller image is not an assembly.");
            var definition = reader.GetAssemblyDefinition();
            var module = reader.GetModuleDefinition();
            var assemblyReferences = reader.AssemblyReferences.Select(handle =>
            {
                var value = reader.GetAssemblyReference(handle);
                return new
                {
                    token = MetadataTokens.GetToken(handle),
                    name = reader.GetString(value.Name),
                    version = value.Version.ToString(),
                    culture = value.Culture.IsNil ? "" : reader.GetString(value.Culture),
                    publicKeyOrToken = Convert.ToHexString(reader.GetBlobBytes(value.PublicKeyOrToken)).ToLowerInvariant(),
                    flags = (int)value.Flags,
                };
            }).OrderBy(value => value.name, StringComparer.Ordinal).ToArray();

            var selected = reader.MemberReferences.Select(handle =>
            {
                var member = reader.GetMemberReference(handle);
                if (member.Parent.Kind != HandleKind.TypeReference) return null;
                var parent = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
                var parentNamespace = reader.GetString(parent.Namespace);
                var parentName = reader.GetString(parent.Name);
                if (parentNamespace != "System.Printing" || parentName is not ("PageMediaSize" or "PageResolution")) return null;
                if (parent.ResolutionScope.Kind != HandleKind.AssemblyReference)
                {
                    throw new InvalidDataException("A selected carrier TypeRef is not owner-qualified by an AssemblyRef.");
                }
                var owner = reader.GetAssemblyReference((AssemblyReferenceHandle)parent.ResolutionScope);
                var ownerName = reader.GetString(owner.Name);
                if (ownerName != "ReachFramework") throw new InvalidDataException("A selected carrier TypeRef resolves outside ReachFramework.");
                return new
                {
                    parent = parentNamespace + "." + parentName,
                    ownerAssembly = ownerName,
                    name = reader.GetString(member.Name),
                    signatureBlob = Convert.ToHexString(reader.GetBlobBytes(member.Signature)).ToLowerInvariant(),
                };
            }).Where(value => value is not null)
              .Select(value => value!)
              .OrderBy(value => value.parent, StringComparer.Ordinal)
              .ThenBy(value => value.name, StringComparer.Ordinal)
              .ThenBy(value => value.signatureBlob, StringComparer.Ordinal)
              .ToArray();
            if (selected.Length != 14 || selected.Select(value => (value.parent, value.name, value.signatureBlob)).Distinct().Count() != 14)
            {
                throw new InvalidDataException("Expected fourteen unique owner-qualified carrier MemberRefs (six constructors, six getters, and two ToString calls).");
            }

            var result = new
            {
                source = path,
                sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),
                identity = new
                {
                    name = reader.GetString(definition.Name),
                    version = definition.Version.ToString(),
                    culture = definition.Culture.IsNil ? "" : reader.GetString(definition.Culture),
                    publicKey = Convert.ToHexString(reader.GetBlobBytes(definition.PublicKey)).ToLowerInvariant(),
                    flags = (int)definition.Flags,
                },
                mvid = reader.GetGuid(module.Mvid),
                assemblyReferences,
                selectedMemberReferences = selected,
            };
            Console.WriteLine(JsonSerializer.Serialize(result, Json));
            return 0;
        }
        catch (Exception error) when (error is ArgumentException or InvalidDataException or IOException or BadImageFormatException)
        {
            Console.Error.WriteLine(error);
            return 2;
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
