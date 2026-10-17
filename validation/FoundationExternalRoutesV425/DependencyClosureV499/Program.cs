using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

// Source only. Root compiles/runs; this is a canonical diagnostic graph.
new ManifestBuilder(args).Run();

internal sealed class ManifestBuilder
{
    private readonly string[] args;
    private readonly string repo;
    private readonly string output;
    private readonly JsonNode plan;
    private readonly JsonObject selection;
    private readonly List<object> packages = new();
    private readonly Dictionary<string, Image> extracted = new();
    private readonly Dictionary<string, List<Image>> supplemental = new(StringComparer.Ordinal);
    private readonly List<object> targets = new();
    private readonly List<object> observations = new();
    private readonly List<string> blockers = new();
    private readonly JsonSerializerOptions options = new() { WriteIndented = true };

    public ManifestBuilder(string[] arguments)
    {
        if (arguments.Length != 6) throw new ArgumentException("usage: Manifest repository canonical.dll inventory.tsv NEW-output-directory reviewed-framework-selection.json authenticated-supplemental-packages.json");
        args = arguments;
        repo = Path.GetFullPath(args[0]);
        output = Path.GetFullPath(args[3]);
        if (Directory.Exists(output)) throw new IOException("Output directory already exists");
        plan = JsonNode.Parse(File.ReadAllText(Path.Combine(repo, "validation/FoundationExternalRoutesV425/selection-plan.json")))!;
        selection = JsonNode.Parse(File.ReadAllText(args[4]))!.AsObject();
    }

    public void Run()
    {
        Directory.CreateDirectory(output);
        Expected(args[1], "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c");
        Expected(args[2], "03e5a4d6954b5f503948edb25be1680235c003daf7270ad17353cf44f302a8dc");
        ExtractReviewedPackages();
        ExtractSupplementalPackages();
        var canonical = Read(args[1]);
        BuildTargets(canonical);
        Write(Path.Combine(output, "observations.json"), new { MigrationReceipt = false, Roles = observations, ExactDependencyBlockers = blockers.Distinct().ToArray() });
        Write(Path.Combine(output, "reviewed-pins.json"), new { Schema = "rpf.foundation-external-route-pins.v425", MigrationReceipt = false, Inventory = FilePin(args[2]), Canonical = Pin(canonical), Compiler = FilePin(Abs((string)plan["Compiler"]!["Path"]!)), Packages = packages, Frameworks = targets });
        Console.WriteLine($"Manifest written; {blockers.Distinct().Count()} exact dependency blockers retained in observations.json. This is not a PASS.");
    }

    private string Abs(string p) => Path.GetFullPath(p, repo);
    private static string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
    private static object FilePin(string p) => new { Path = Path.GetFullPath(p), Sha256 = Hash(p) };
    private static void Expected(string path, string hash) { if (Hash(path) != hash) throw new InvalidDataException("Hash mismatch: " + path); }
    private void Write(string path, object value) { using var f = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(f, value, options); }
    private static object Pin(Image x) => new { x.Path, x.Sha256, x.Identity, x.PackageId, x.PackageVersion, x.Entry };

    private static Image Read(string path, string id = "", string version = "", string entry = "")
    {
        using var pe = new PEReader(File.OpenRead(path));
        var md = pe.GetMetadataReader();
        var a = md.GetAssemblyDefinition();
#pragma warning disable CA5350 // ECMA-335 requires SHA-1 for CLI public-key-token derivation.
        string Token(byte[] key, bool full) => key.Length == 0 ? "null" : Convert.ToHexString(full ? SHA1.HashData(key).TakeLast(8).Reverse().ToArray() : key).ToLowerInvariant();
#pragma warning restore CA5350
        var identity = new Identity(md.GetString(a.Name), a.Version.ToString(), md.GetString(a.Culture), Token(md.GetBlobBytes(a.PublicKey), true));
        var refs = md.AssemblyReferences.Select(h => { var r = md.GetAssemblyReference(h); return new Identity(md.GetString(r.Name), r.Version.ToString(), md.GetString(r.Culture), Token(md.GetBlobBytes(r.PublicKeyOrToken), (r.Flags & AssemblyFlags.PublicKey) != 0)); }).ToArray();
        return new Image(Path.GetFullPath(path), Hash(path), identity, id, version, entry, refs, md.GetGuid(md.GetModuleDefinition().Mvid).ToString());
    }

    private void ExtractReviewedPackages()
    {
        foreach (var p in plan["Packages"]!.AsArray())
        {
            string id = (string)p!["Id"]!, version = (string)p["Version"]!, archive = Abs((string)p["ArchivePath"]!), nuspec = Abs((string)p["NuspecPath"]!);
            Expected(archive, (string)p["ArchiveSha256"]!); Expected(nuspec, (string)p["NuspecSha256"]!);
            using var zip = ZipFile.OpenRead(archive);
            var nuspecEntries = zip.Entries.Where(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (nuspecEntries.Length != 1) throw new InvalidDataException("Ambiguous nuspec: " + archive);
            using (var stream = nuspecEntries[0].Open()) using (var bytes = new MemoryStream()) { stream.CopyTo(bytes); if (!bytes.ToArray().SequenceEqual(File.ReadAllBytes(nuspec))) throw new InvalidDataException("Archive nuspec differs: " + archive); }
            packages.Add(new { Id = id, Version = version, SourceUrl = (string)p["SourceUrl"]!, Archive = FilePin(archive), Nuspec = FilePin(nuspec) });
            foreach (string tfm in new[] { "net8.0", "net9.0", "net10.0" })
            {
                string entry = (id == "System.Windows.Extensions" ? "runtimes/win/lib/" : "lib/") + tfm + "/" + id + ".dll";
                var entries = zip.Entries.Where(e => e.FullName == entry).ToArray();
                if (entries.Length != 1) throw new InvalidDataException("Missing/duplicate archive entry: " + entry);
                string path = Path.Combine(output, id, entry); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entries[0].ExtractToFile(path); extracted.Add(id + "/" + tfm, Read(path, id, version, entry));
            }
        }
    }

    private void ExtractSupplementalPackages()
    {
        // Supplemental packages are authenticated inputs, never name-only fallbacks.
        var supplementalPlan = JsonNode.Parse(File.ReadAllText(args[5]))!.AsObject();
        foreach (var p in supplementalPlan["Packages"]!.AsArray())
        {
            string id = (string)p!["Id"]!, version = (string)p["Version"]!;
            string archive = Abs((string)p["ArchivePath"]!), nuspec = Abs((string)p["NuspecPath"]!);
            string expectedUrl = $"https://api.nuget.org/v3-flatcontainer/{id.ToLowerInvariant()}/{version.ToLowerInvariant()}/{id.ToLowerInvariant()}.{version.ToLowerInvariant()}.nupkg";
            if ((string)p["SourceUrl"]! != expectedUrl) throw new InvalidDataException("Non-official supplemental URL");
            Expected(archive, (string)p["ArchiveSha256"]!); Expected(nuspec, (string)p["NuspecSha256"]!);
            using var zip = ZipFile.OpenRead(archive);
            var ns = zip.Entries.Where(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (ns.Length != 1) throw new InvalidDataException("Ambiguous supplemental nuspec");
            using (var stream = ns[0].Open()) using (var bytes = new MemoryStream()) { stream.CopyTo(bytes); if (!bytes.ToArray().SequenceEqual(File.ReadAllBytes(nuspec))) throw new InvalidDataException("Supplemental nuspec differs"); }
            var xml = System.Xml.Linq.XDocument.Load(nuspec);
            var metadata = xml.Root!.Elements().Single(e => e.Name.LocalName == "metadata");
            if (metadata.Elements().Single(e => e.Name.LocalName == "id").Value != id || metadata.Elements().Single(e => e.Name.LocalName == "version").Value != version) throw new InvalidDataException("Supplemental package identity differs");
            packages.Add(new { Id = id, Version = version, SourceUrl = expectedUrl, Archive = FilePin(archive), Nuspec = FilePin(nuspec) });
            foreach (var target in plan["Frameworks"]!.AsArray())
            foreach (string role in new[] { "Compiler", "Runtime" })
            {
                string tfm = (string)target!["Tfm"]!;
                foreach (var selectedEntry in p["Entries"]![tfm]![role]!.AsArray())
                {
                    string entry = (string)selectedEntry!;
                    // Archive paths are data; extraction cannot escape the fresh output directory.
                    if (entry.Contains('\\') || entry.Split('/').Any(x => x is ".." or "." or "") || Path.IsPathRooted(entry)) throw new InvalidDataException("Unsafe supplemental entry");
                    var matches = zip.Entries.Where(e => e.FullName == entry).ToArray();
                    if (matches.Length != 1) throw new InvalidDataException("Missing/duplicate supplemental entry: " + entry);
                    string path = Path.Combine(output, "supplemental", id, entry);
                    if (!File.Exists(path)) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); matches[0].ExtractToFile(path); }
                    var key = tfm + "/" + role;
                    if (!supplemental.TryGetValue(key, out var list)) supplemental.Add(key, list = new List<Image>());
                    list.Add(Read(path, id, version, entry));
                }
            }
        }
    }

    private void BuildTargets(Image canonical)
    {
        foreach (var t in plan["Frameworks"]!.AsArray())
        {
            string tfm = (string)t!["Tfm"]!, asset = (string)t["PackageAssetTfm"]!;
            var roles = new Dictionary<string, object[]>();
            foreach (string role in new[] { "Compiler", "Runtime" })
            {
                roles.Add(role, BuildRole(tfm, asset, role));
            }
            string invocation = Path.Combine(output, tfm + "-oracle-selection.json");
            Write(invocation, new { Kind = "canonical-oracle selection; not a product build or compiler invocation", ReviewedSelection = FilePin(args[4]), SupplementalSelection = FilePin(args[5]), Compiler = roles["Compiler"], Runtime = roles["Runtime"] });
            targets.Add(new { Tfm = tfm, PackageAssetTfm = asset, SourceKind = "canonical-oracle", ObservedSource = Pin(canonical), CompilerInvocation = FilePin(invocation), Compiler = roles["Compiler"], Runtime = roles["Runtime"] });
        }
    }

    private object[] BuildRole(string tfm, string asset, string role)
    {
        // Exact directories explicitly reviewed by root, never globbed into graph.
        string dir = Path.GetFullPath((string)selection[tfm]![role]!);
        var images = new Dictionary<string, Image>(StringComparer.Ordinal);
        var queue = new Queue<Image>();
        void Add(Image x) { if (images.TryGetValue(x.Identity.Name, out var old)) { if (old.Path != x.Path) throw new InvalidDataException("Duplicate owner: " + x.Identity.Name); return; } images.Add(x.Identity.Name, x); queue.Enqueue(x); }
        foreach (var id in new[] { "System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions" }) Add(extracted[id + "/" + asset]);
        // Explicit package candidates own matching names before framework traversal;
        // every AssemblyRef identity is still compared exactly below.
        foreach (var image in supplemental.GetValueOrDefault(tfm + "/" + role) ?? new List<Image>()) Add(image);
        Add(Read(Path.Combine(dir, "System.ObjectModel.dll")));
        while (queue.Count != 0)
        {
            var image = queue.Dequeue();
            foreach (var reference in image.References)
            {
                if (reference.Name == "WindowsBase") { blockers.Add($"{tfm}/{role}: {image.Identity.Name} references source WindowsBase {reference}"); continue; }
                if (!images.TryGetValue(reference.Name, out var found))
                {
                    string path = Path.Combine(dir, reference.Name + ".dll");
                    if (!File.Exists(path)) { blockers.Add($"{tfm}/{role}: missing {reference} required by {image.Path}"); continue; }
                    found = Read(path); Add(found);
                }
                if (found.Identity != reference) blockers.Add($"{tfm}/{role}: {image.Identity.Name} requires {reference}; selected {found.Identity} at {found.Path}");
            }
        }
        observations.Add(new { Tfm = tfm, Role = role, FrameworkDirectory = dir, Images = images.Values.OrderBy(x => x.Identity.Name, StringComparer.Ordinal).ToArray() });
        return images.Values.OrderBy(x => x.Identity.Name, StringComparer.Ordinal).Select(Pin).ToArray();
    }
}
record Identity(string Name, string Version, string Culture, string Token);
record Image(string Path, string Sha256, Identity Identity, string PackageId, string PackageVersion, string Entry, Identity[] References, string Mvid);
