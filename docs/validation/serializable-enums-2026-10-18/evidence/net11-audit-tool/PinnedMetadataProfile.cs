using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;

// Private v3502 hardening proposal. Nothing in this directory has been built or run.
internal static class PinnedMetadataProfile
{
    internal sealed record Row(string Role, string Owner, string Hash, string Path);
    private sealed record Image(byte[] Bytes, string Hash, AssemblyName Identity, string PublicKey);
    private static readonly Dictionary<(string Path, string Hash), Row[]> Validated = new();
    private static readonly Dictionary<string, Image> Images = new(StringComparer.Ordinal);
    private const string AuthorityHash = "74a8b86dea27e199b0a5b8785c82eb269821cba5c5efb25bf560b3e87bc3cae3";
    private const string CandidateNet11CoreAuthorityHash = "cb2e85b3355765ed8c7dd6fe6a328f52c9f8183b4c2163b5476c0fb6b4a8afcd";
    private static readonly string[] Owners = ["WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon", "System.Windows.Input.Manipulations", "UIAutomationTypes", "UIAutomationClient", "UIAutomationProvider", "ReachFramework", "System.Printing", "PresentationFramework.Aero", "PresentationFramework.Aero2", "PresentationFramework.AeroLite", "PresentationFramework.Classic", "PresentationFramework.Luna", "PresentationFramework.Royale"];
    private static readonly string[] Absent = ["PresentationUI", "System.Windows.Presentation"];
    private static readonly string[] Dependencies = ["RPF.Core", "AngleSharp", "ReactiveUI.Primitives", "ReactiveUI.Primitives.Core", "ReactiveUI.Disposables"];
    internal static string Hash(string path) => HashBytes(File.ReadAllBytes(path));
    private static string HashBytes(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static void RequireHash(byte[] bytes, string hash, string source)
    {
        if (hash.Length != 64 || hash.Any(c => c is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')) || HashBytes(bytes) != hash)
            throw new InvalidDataException("SHA-256 mismatch/noncanonical hash: " + source);
    }
    private static Row[] Authority()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "authority", "genuine-reference.tsv");
        var bytes = File.ReadAllBytes(path);
        RequireHash(bytes, AuthorityHash, "retained v3340 authority");
        return Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('\t')).Where(r => r.Length == 3)
            .Select(r => new Row(r[0], Path.GetFileNameWithoutExtension(r[2]), r[1], r[2])).ToArray();
    }
    private static Row[] CandidateNet11CoreAuthority()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "authority", "candidate-net11-core.tsv");
        var bytes = File.ReadAllBytes(path);
        RequireHash(bytes, CandidateNet11CoreAuthorityHash, "pinned .NET 11 candidate core authority");
        return Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('\t')).Where(r => r.Length == 3)
            .Select(r => new Row(r[0], Path.GetFileNameWithoutExtension(r[2]), r[1], r[2])).ToArray();
    }
    internal static Row[] Read(string path, string hash)
    {
        var bytes = File.ReadAllBytes(path);
        RequireHash(bytes, hash, "manifest " + path);
        var rows = Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('\t')).Select(r => r.Length == 4 ? new Row(r[0], r[1], r[2], r[3]) : throw new InvalidDataException("Malformed manifest")).ToArray();
        if (rows.Select(r => (r.Role == "core" ? "core:" : "primary:") + r.Owner).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Length)
            throw new InvalidDataException("Duplicate owner inventory");
        var expectedCore = Authority().Where(r => r.Role == "core").ToArray();
        var core = rows.Where(r => r.Role == "core").ToArray();
        var candidateNet11Core = CandidateNet11CoreAuthority();
        static bool SameCore(Row[] actual, Row[] expected) => actual.Select(r => (r.Owner, r.Hash, r.Path)).OrderBy(r => r.Owner, StringComparer.Ordinal)
            .SequenceEqual(expected.Select(r => (r.Owner, r.Hash, r.Path)).OrderBy(r => r.Owner, StringComparer.Ordinal));
        if (expectedCore.Length != 167 || candidateNet11Core.Length != 167 ||
            (!SameCore(core, expectedCore) && !SameCore(core, candidateNet11Core)))
            throw new InvalidDataException("Exact retained 167-file official core authority required");
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            if (r.Role == "absent")
            {
                if (r.Hash != "-" || r.Path != "-") throw new InvalidDataException("Malformed absent owner");
                continue;
            }
            if (r.Role is not ("primary" or "core" or "dependency") || Path.GetFullPath(r.Path) != r.Path || Path.GetFileName(r.Path) != r.Owner + ".dll" || !paths.Add(r.Path))
                throw new InvalidDataException("Noncanonical/duplicate physical owner: " + r.Path);
            // Hash and parse the same captured bytes. Subsequent extraction never reopens them.
            var captured = File.ReadAllBytes(r.Path);
            RequireHash(captured, r.Hash, r.Path);
            using var pe = new PEReader(new MemoryStream(captured, writable: false));
            var reader = pe.GetMetadataReader();
            var definition = reader.GetAssemblyDefinition();
            var key = reader.GetBlobBytes(definition.PublicKey);
            var identity = new AssemblyName { Name = reader.GetString(definition.Name), Version = definition.Version,
                CultureName = definition.Culture.IsNil ? "" : reader.GetString(definition.Culture),
                Flags = (AssemblyNameFlags)((int)definition.Flags & (int)AssemblyNameFlags.Retargetable),
                ContentType = (definition.Flags & AssemblyFlags.WindowsRuntime) != 0 ? AssemblyContentType.WindowsRuntime : AssemblyContentType.Default };
            identity.SetPublicKey(key);
            if (identity.Name != r.Owner) throw new InvalidDataException("Physical owner identity: " + r.Path);
            var image = new Image(captured, r.Hash, identity, Convert.ToHexStringLower(key));
            if (Images.TryGetValue(r.Path, out var previous))
            {
                if (previous.Hash != image.Hash || previous.Identity.FullName != image.Identity.FullName || previous.PublicKey != image.PublicKey)
                    throw new InvalidDataException("Conflicting/replaced physical image across actors: " + r.Path);
            }
            else Images.Add(r.Path, image);
        }
        Validated[(path, hash)] = rows;
        return rows;
    }
    internal static void ValidateActors(Row[] candidate, Row[] reference, Row[] runtime)
    {
        static void Inventory(IEnumerable<string> actual, IEnumerable<string> expected, string description)
        {
            if (!actual.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal))
                throw new InvalidDataException("Exact actor inventory required: " + description);
        }
        var official = Authority().Where(r => r.Role == "primary").ToArray();
        if (official.Length != 50) throw new InvalidDataException("Retained 50-owner reference inventory required");
        Inventory(reference.Where(r => r.Role == "primary").Select(r => r.Owner), official.Select(r => r.Owner), "reference");
        if (reference.Any(r => r.Role is "dependency" or "absent")) throw new InvalidDataException("Reference actor roles");
        foreach (var row in reference.Where(r => r.Role == "primary"))
            if (!official.Any(r => r.Owner == row.Owner && r.Hash == row.Hash && r.Path == row.Path)) throw new InvalidDataException("Reference authority membership: " + row.Owner);
        foreach (var actor in new[] { candidate, runtime })
        {
            Inventory(actor.Where(r => r.Role == "primary").Select(r => r.Owner), Owners, "17 selected owners");
            Inventory(actor.Where(r => r.Role == "absent").Select(r => r.Owner), Absent, "two absent zero-enum owners");
            foreach (var row in actor.Where(r => r.Role == "primary"))
            {
                var expected = Images[reference.Single(r => r.Role == "primary" && r.Owner == row.Owner).Path];
                var actual = Images[row.Path];
                if (actual.Identity.FullName != expected.Identity.FullName || actual.PublicKey != expected.PublicKey)
                    throw new InvalidDataException("Full identity/public key differs from own genuine REF owner: " + row.Owner);
            }
        }
        Inventory(candidate.Where(r => r.Role == "dependency").Select(r => r.Owner), Dependencies, "five physical candidate supports");
        if (runtime.Any(r => r.Role == "dependency")) throw new InvalidDataException("Runtime support expansion forbidden");
        var authorityPaths = reference.Concat(runtime).Where(r => r.Role != "absent").Select(r => r.Path).ToHashSet(StringComparer.Ordinal);
        if (candidate.Where(r => r.Role is "primary" or "dependency").Any(r => authorityPaths.Contains(r.Path)))
            throw new InvalidDataException("Candidate actor cannot consume physical authority inputs");
    }
    public static string[] Resolve(string[] args)
    {
        if (args.Length != 6 || args[1] != "enum-batch-v3497" || !Validated.TryGetValue((args[2], args[3]), out var rows))
            throw new ArgumentException("Prevalidated explicit enum profile required");
        if (Hash(args[2]) != args[3]) throw new InvalidDataException("Manifest changed during batch");
        if (!rows.Any(r => r.Role == "primary" && r.Path == args[4])) throw new InvalidDataException("Target not primary");
        // Same primary-over-core-facade precedence as accepted v3350, within this actor only.
        return rows.Where(r => r.Role is "primary" or "dependency").Concat(rows.Where(r => r.Role == "core"))
            .GroupBy(r => r.Owner, StringComparer.OrdinalIgnoreCase).Select(g => g.First().Path).ToArray();
    }
    internal static byte[] ReadPinnedImage(string path) => Images[path].Bytes.ToArray();
    internal static string PinnedHash(string path) => Images[path].Hash;
    internal static MetadataLoadContext CreateContext(IEnumerable<string> paths)
    {
        var selectedPaths = paths.ToArray();
        var corePath = selectedPaths.Single(p => Images[p].Identity.Name == "System.Runtime");
        return new(new FrozenResolver(selectedPaths), Images[corePath].Identity.FullName);
    }
    private sealed class FrozenResolver(IEnumerable<string> paths) : MetadataAssemblyResolver
    {
        private readonly Dictionary<string, Image> selected = paths.ToDictionary(p => Images[p].Identity.Name!, p => Images[p], StringComparer.OrdinalIgnoreCase);
        public override Assembly? Resolve(MetadataLoadContext context, AssemblyName assemblyName)
        {
            if (assemblyName.Name is null || !selected.TryGetValue(assemblyName.Name, out var image))
                throw new FileNotFoundException("Outside immutable actor closure: " + assemblyName.FullName);
            if (!string.Equals(assemblyName.CultureName ?? "", image.Identity.CultureName ?? "", StringComparison.OrdinalIgnoreCase) ||
                assemblyName.ContentType != image.Identity.ContentType ||
                !(assemblyName.GetPublicKeyToken() ?? []).SequenceEqual(image.Identity.GetPublicKeyToken() ?? []) ||
                (assemblyName.Version is not null && image.Identity.Version is not null && assemblyName.Version > image.Identity.Version))
                throw new FileLoadException("Requested identity/key is incompatible with pinned actor definition: " + assemblyName.FullName);
            // Resolve only the actor's explicitly selected physical definition. Definition
            // identity/key validation is above. Lower requested reference versions can
            // unify to the actor's selected version, as in accepted PathAssemblyResolver.
            return context.LoadFromByteArray(image.Bytes.ToArray());
        }
    }
}
