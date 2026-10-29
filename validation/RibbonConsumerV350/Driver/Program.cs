using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using NuGet.Packaging;

return Driver.MainEntry(args);

internal static class Driver
{
    private const string Ribbon = "System.Windows.Controls.Ribbon.dll";
    private const string Extensions = "System.Windows.Extensions.dll";
    private const string OfficialHash = "5848e2f105227e8877f9152e012bb84f8454bc4d929b608ddad4106f03aa8de6";
    private const string XmlHash = "b374ba201871c8fe5ef0d65aef70a53d434535f526e9d06782746eb19ae76271";
    private const string RibbonIdentity = "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
    private static readonly string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private static readonly string[] Ids = ["RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Linux.DBus", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Browser.Servo", "RPF.Sdk", "RPF.Ribbon"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private sealed record PackagePin(string Path, string Id, string Version, string Sha256);
    private sealed record Artifact(string Path, string Sha256, string Pdb, string PdbSha256, Guid Mvid, Dictionary<string, string> SourceDocuments);
    private sealed record Context(string Repo, string Work, string Feed, string Version, string Config, string ConfigSha256, string Official, string OfficialSha256, string ProducerSnapshotSha256, Dictionary<string, string> SourcePins, Dictionary<string, string> FixturePins, PackagePin[] Packages, Artifact Driver, Dictionary<string, string> HashToolPins);
    private sealed record Asset(string Library, string Kind, string Path);
    private sealed record ResolvedInputs(string[] Directories, Dictionary<string, string> Files);
    private sealed record PackageHashes(string Archive, string Sha256, string ArchiveSha512, string ContentSha512);
    private sealed record PackageOriginProof(string Library, string? Sha512, PackageHashes Hashes, JsonNode Metadata, string? SourceArchive, string? SourceArchiveSha256);

    internal static int MainEntry(string[] args)
    {
        try
        {
            Require(args.Length > 0, "prepare REPO FEED VERSION NEW_WORK OFFICIAL_NUPKG [APPROVED_FALLBACK_DIRECTORY] | positive WORK [TFM_CSV] [MODE_CSV] | negative WORK [TFM_CSV] | evaluate-windows WORK [TFM_CSV] | evaluate-globals WORK [TFM_CSV] | post WORK | hash-probe ARCHIVE_OR_DIRECTORY | forwarder-probe SYSTEM_XAML_DLL GENUINE_EXTENSIONS_DLL");
            switch (args[0])
            {
                case "prepare": Require(args.Length is 6 or 7, "prepare arguments"); Prepare(args); break;
                case "positive": Require(args.Length is >= 2 and <= 4, "positive arguments"); Positive(Read(args[1]), Select(args, 2, Frameworks), Select(args, 3, ["direct", "direct-integrated", "sdk", "sdk-integrated"])); break;
                case "negative": Require(args.Length is 2 or 3, "negative arguments"); Negative(Read(args[1]), Select(args, 2, Frameworks)); break;
                case "evaluate-windows": Require(args.Length is 2 or 3, "evaluate-windows arguments"); Windows(Read(args[1]), Select(args, 2, Frameworks)); break;
                case "evaluate-globals": Require(args.Length is 2 or 3, "evaluate-globals arguments"); Globals(Read(args[1]), Select(args, 2, Frameworks)); break;
                case "post": Require(args.Length == 2, "post arguments"); Post(Read(args[1])); break;
                case "forwarder-probe": Require(args.Length == 3, "forwarder-probe arguments"); ForwarderProbe(Absolute(args[1]), Absolute(args[2])); break;
                case "hash-probe":
                    Require(args.Length == 2, "hash-probe ARCHIVE_OR_DIRECTORY");
                    var probePath = Absolute(args[1]);
                    var probeFiles = Directory.Exists(probePath) ? Directory.GetFiles(probePath, "*.nupkg", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray() : [probePath];
                    Require(probeFiles.Length > 0, "hash-probe archives required");
                    var probes = probeFiles.Select(file =>
                    {
                        var hashes = ReadPackageHashes(file); var metadataPath = Path.Combine(Path.GetDirectoryName(file)!, ".nupkg.metadata");
                        var metadata = File.Exists(metadataPath) ? JsonNode.Parse(File.ReadAllText(metadataPath)) : null;
                        if (File.Exists(file + ".sha512")) Require(File.ReadAllText(file + ".sha512").Trim() == hashes.ArchiveSha512, "probe raw archive SHA512 " + file);
                        if (metadata != null) Require((string?)metadata["contentHash"] == hashes.ContentSha512, "probe independently recomputed content SHA512 " + file);
                        return new { Hashes = hashes, Metadata = metadata };
                    }).ToArray();
                    Console.WriteLine(JsonSerializer.Serialize(new { HashToolPins = HashToolSnapshot(), Packages = probes }, Json)); break;
                default: throw new InvalidDataException("unknown command " + args[0]);
            }
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static string[] Select(string[] args, int index, string[] allowed)
    {
        var selected = args.Length > index ? args[index].Split(',') : allowed;
        Require(selected.Length > 0 && selected.Distinct(StringComparer.Ordinal).Count() == selected.Length && selected.All(value => allowed.Contains(value, StringComparer.Ordinal)), "unknown, empty or duplicate selector");
        return selected;
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidDataException("V350: " + message); }
    private static string Absolute(string path) { Require(Path.IsPathFullyQualified(path), "absolute path required: " + path); return Path.GetFullPath(path); }
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Hash(string path) => Hash(File.ReadAllBytes(path));
    private static PackageHashes ReadPackageHashes(string file)
    {
        using var reader = new PackageArchiveReader(file);
        // No callback: recompute from the archive, never from a cached hash or metadata receipt.
        var content = reader.GetContentHash(CancellationToken.None);
        return new PackageHashes(file, Hash(file), Convert.ToBase64String(SHA512.HashData(File.ReadAllBytes(file))), content);
    }
    private static Dictionary<string, string> HashToolSnapshot() => Directory.GetFiles(Path.GetDirectoryName(typeof(Driver).Assembly.Location)!, "*.dll")
        .Where(path => Path.GetFileName(path).StartsWith("NuGet.", StringComparison.Ordinal) || Path.GetFileName(path) is "Newtonsoft.Json.dll" or "System.Security.Cryptography.Pkcs.dll")
        .Order(StringComparer.Ordinal).ToDictionary(path => path, Hash, StringComparer.Ordinal);
    private static void Save(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
    private static string Approved(string tfm) => tfm switch
    {
        "net8.0" => "234216d125b119d4b83c8fedf76b9b766c74fc4f185beeb0a7de1d49dc54acce",
        "net9.0" => "17afa41d3fde99f68302fca083d26f37c072892a93f885a5165c912a27c5dcce",
        "net10.0" or "net11.0" => "54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9",
        _ => throw new InvalidDataException("unapproved TFM " + tfm)
    };
    private static byte[] Entry(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name) ?? throw new InvalidDataException("missing package entry " + name);
        using var input = entry.Open(); using var output = new MemoryStream(); input.CopyTo(output); return output.ToArray();
    }
    private static (string Id, string Version, XDocument Xml) Identity(ZipArchive zip)
    {
        var entry = zip.Entries.Single(row => !row.FullName.Contains('/') && row.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
        using var stream = entry.Open(); var xml = XDocument.Load(stream);
        var metadata = xml.Root!.Elements().Single(row => row.Name.LocalName == "metadata");
        return (metadata.Elements().Single(row => row.Name.LocalName == "id").Value, metadata.Elements().Single(row => row.Name.LocalName == "version").Value, xml);
    }
    private static Guid Mvid(byte[] bytes) { using var pe = new PEReader(new MemoryStream(bytes)); var md = pe.GetMetadataReader(); return md.GetGuid(md.GetModuleDefinition().Mvid); }
    private static string Target(MetadataReader md)
    {
        foreach (var handle in md.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = md.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
            var member = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = md.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (md.GetString(type.Name) != "TargetFrameworkAttribute" || md.GetString(type.Namespace) != "System.Runtime.Versioning") continue;
            var blob = md.GetBlobReader(attribute.Value); Require(blob.ReadUInt16() == 1, "custom attribute prolog"); return blob.ReadSerializedString()!;
        }
        throw new InvalidDataException("no TargetFrameworkAttribute");
    }
    private static void CheckRibbon(byte[] bytes, string tfm)
    {
        using var pe = new PEReader(new MemoryStream(bytes)); var md = pe.GetMetadataReader(); var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "System.Windows.Controls.Ribbon" && assembly.Version == new Version(10, 0, 0, 0) && md.GetString(assembly.Culture).Length == 0, "canonical Ribbon name/version/neutral culture");
        Require(Convert.ToHexString(md.GetBlobBytes(assembly.PublicKey)) == "00000000000000000400000000000000", "complete canonical ECMA public key");
        Require(Target(md) == ".NETCoreApp,Version=v" + tfm[3..], "actual Ribbon target " + tfm);
        var types = md.TypeDefinitions.Select(md.GetTypeDefinition).Where(row => (row.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public).Select(row => md.GetString(row.Namespace) + "." + md.GetString(row.Name)).Order().ToArray();
        string[] expected = ["System.Windows.Controls.Ribbon.RibbonControlLength", "System.Windows.Controls.Ribbon.RibbonControlLengthConverter", "System.Windows.Controls.Ribbon.RibbonControlLengthUnitType"];
        Require(types.SequenceEqual(expected.Order()), "exact current three public Ribbon types");
    }
    private static void CheckForwarder(byte[] bytes, string tfm)
    {
        using var pe = new PEReader(new MemoryStream(bytes)); var md = pe.GetMetadataReader();
        Require(Target(md) == ".NETCoreApp,Version=v" + tfm[3..], "actual System.Xaml target " + tfm);
        var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "System.Xaml" && assembly.Version == new Version(10, 0, 0, 0) && md.GetString(assembly.Culture).Length == 0 && Convert.ToHexString(md.GetBlobBytes(assembly.PublicKey)) == "00000000000000000400000000000000", "canonical System.Xaml full name/version/culture/ECMA key");
        Require(!md.TypeDefinitions.Select(md.GetTypeDefinition).Any(row => md.GetString(row.Namespace) == "System.Xaml.Permissions" && md.GetString(row.Name) == "XamlAccessLevel"), "no local AccessLevel shadow");
        var rows = md.ExportedTypes.Select(md.GetExportedType).Where(row => md.GetString(row.Namespace) == "System.Xaml.Permissions" && md.GetString(row.Name) == "XamlAccessLevel").ToArray();
        Require(rows.Length == 1 && (rows[0].Attributes & (TypeAttributes)0x00200000) != 0 && rows[0].Implementation.Kind == HandleKind.AssemblyReference, "one true AccessLevel forwarder");
        var reference = md.GetAssemblyReference((AssemblyReferenceHandle)rows[0].Implementation);
        Require(md.GetString(reference.Name) == "System.Windows.Extensions" && reference.Version == new Version(10, 0, 0, 0) && md.GetString(reference.Culture).Length == 0 && Convert.ToHexString(md.GetBlobBytes(reference.PublicKeyOrToken)) == "CC7B13FFCD2DDD51", "genuine AccessLevel owner identity");
    }
    private static void ForwarderProbe(string xamlPath, string ownerPath)
    {
        // Read public ECMA metadata only; never load or execute the target assemblies or inspect method bodies.
        using var xamlPe = new PEReader(File.OpenRead(xamlPath)); var xaml = xamlPe.GetMetadataReader();
        using var ownerPe = new PEReader(File.OpenRead(ownerPath)); var owner = ownerPe.GetMetadataReader();
        var ownerIdentity = AssemblyName.GetAssemblyName(ownerPath);
        var forwarders = xaml.ExportedTypes.Select(xaml.GetExportedType).Where(row => xaml.GetString(row.Namespace) == "System.Xaml.Permissions" && xaml.GetString(row.Name) == "XamlAccessLevel").Select(row => new
        {
            Namespace = xaml.GetString(row.Namespace), Name = xaml.GetString(row.Name), Attributes = row.Attributes.ToString(), IsForwarder = row.IsForwarder, ImplementationKind = row.Implementation.Kind.ToString(),
            AssemblyReferenceRow = row.Implementation.Kind == HandleKind.AssemblyReference ? System.Reflection.Metadata.Ecma335.MetadataTokens.GetRowNumber((AssemblyReferenceHandle)row.Implementation) : 0
        }).ToArray();
        var references = xaml.AssemblyReferences.Select(handle =>
        {
            var reference = xaml.GetAssemblyReference(handle); var hasFullKey = (reference.Flags & AssemblyFlags.PublicKey) != 0;
            var key = xaml.GetBlobBytes(reference.PublicKeyOrToken); var expectedKey = hasFullKey ? ownerIdentity.GetPublicKey() : ownerIdentity.GetPublicKeyToken();
            return new
            {
                Row = System.Reflection.Metadata.Ecma335.MetadataTokens.GetRowNumber(handle), Name = xaml.GetString(reference.Name), Version = reference.Version.ToString(), Culture = xaml.GetString(reference.Culture), Flags = reference.Flags.ToString(),
                PublicKeyOrToken = Convert.ToHexString(key), ExpectedOwnerKeyOrToken = Convert.ToHexString(expectedKey ?? []),
                MatchesOwnerIdentity = xaml.GetString(reference.Name) == ownerIdentity.Name && reference.Version == ownerIdentity.Version && xaml.GetString(reference.Culture) == (ownerIdentity.CultureName ?? "") && key.SequenceEqual(expectedKey ?? [])
            };
        }).Where(row => row.Name == "System.Windows.Extensions" || forwarders.Any(forwarder => forwarder.AssemblyReferenceRow == row.Row)).ToArray();
        var definitions = owner.TypeDefinitions.Select(owner.GetTypeDefinition).Where(row => owner.GetString(row.Namespace) == "System.Xaml.Permissions" && owner.GetString(row.Name) == "XamlAccessLevel").Select(row => new
        {
            Namespace = owner.GetString(row.Namespace), Name = owner.GetString(row.Name), Attributes = row.Attributes.ToString(), Public = (row.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Status = "DIAGNOSTIC_ONLY", Scope = "Public assembly identities, AccessLevel forwarding and public destination declaration; no private IL or target assembly execution",
            Xaml = new { Path = xamlPath, Sha256 = Hash(xamlPath), Identity = AssemblyName.GetAssemblyName(xamlPath).FullName, Target = Target(xaml), Forwarders = forwarders, References = references },
            Owner = new { Path = ownerPath, Sha256 = Hash(ownerPath), Identity = ownerIdentity.FullName, Target = Target(owner), PublicKey = Convert.ToHexString(ownerIdentity.GetPublicKey() ?? []), PublicKeyToken = Convert.ToHexString(ownerIdentity.GetPublicKeyToken() ?? []), Definitions = definitions }
        }, Json));
    }
    private static void CheckXaml(ZipArchive zip, ZipArchive official, string repo)
    {
        var info = Identity(zip);
        Require(!info.Xml.Descendants().Any(row => row.Name.LocalName == "dependency" && (string?)row.Attribute("id") is string id && (id is "System.Windows.Extensions" or "System.Drawing.Common" or "RPF.System.Xaml.Build" || id.Contains("ExtensionsOwner", StringComparison.Ordinal))), "official input/task/Drawing must not leak as package dependency");
        Require(!zip.Entries.Any(row => Path.GetFileName(row.FullName).StartsWith("Microsoft.Build", StringComparison.OrdinalIgnoreCase)), "no redistributed host MSBuild assemblies");
        Require(zip.Entries.Where(row => Path.GetFileName(row.FullName).Equals(Extensions, StringComparison.OrdinalIgnoreCase)).Select(row => row.FullName).Order().SequenceEqual(Frameworks.Select(tfm => "lib/" + tfm + "/" + Extensions).Order()), "exact four normal lib Extensions entries");
        foreach (var tfm in Frameworks)
        {
            var bytes = Entry(zip, "lib/" + tfm + "/" + Extensions);
            Require(Hash(bytes) == Approved(tfm) && bytes.SequenceEqual(Entry(official, "runtimes/win/lib/" + (tfm == "net11.0" ? "net10.0" : tfm) + "/" + Extensions)), "byte-preserved pinned genuine Extensions " + tfm);
            Require(Hash(Entry(zip, "lib/" + tfm + "/System.Windows.Extensions.xml")) == XmlHash, "genuine XML " + tfm);
            CheckForwarder(Entry(zip, "lib/" + tfm + "/System.Xaml.dll"), tfm);
        }
        Require(Entry(zip, "buildTransitive/RPF.System.Xaml.targets").SequenceEqual(File.ReadAllBytes(Path.Combine(repo, "src/RPF.System.Xaml/buildTransitive/RPF.System.Xaml.targets"))), "packed actual source ownership policy");
        var task = Entry(zip, "buildTransitive/tools/net8.0/RPF.System.Xaml.Build.dll");
        Require(Hash(task) == Hash(Path.Combine(repo, "build/tasks/SystemWindowsExtensionsOwner/bin/Release/net8.0/RPF.System.Xaml.Build.dll")), "private task equals actual root-built helper artifact");
        using (var pe = new PEReader(new MemoryStream(task))) Require(Target(pe.GetMetadataReader()) == ".NETCoreApp,Version=v8.0", "net8 private helper");
        var acquisition = XDocument.Load(Path.Combine(repo, "build/SystemWindowsExtensions.Official.props"));
        var package = acquisition.Descendants("PackageReference").Single(row => (string?)row.Attribute("Include") == "System.Windows.Extensions");
        Require((string?)package.Attribute("PrivateAssets") == "all" && (string?)package.Attribute("IncludeAssets") == "none", "official package input remains private");
        var project = acquisition.Descendants("ProjectReference").Single(row => ((string?)row.Attribute("Include"))?.Contains("ExtensionsOwner", StringComparison.Ordinal) == true);
        Require((string?)project.Attribute("PrivateAssets") == "all" && (string?)project.Attribute("ReferenceOutputAssembly") == "false", "helper remains private");
        Require(XDocument.Load(Path.Combine(repo, "build/tasks/SystemWindowsExtensionsOwner/Directory.Build.props")).Descendants("IsPackable").Any(row => row.Value == "false"), "helper nonpackable");
        const string prefix = "third-party/System.Windows.Extensions/10.0.13/";
        var provenance = Entry(zip, prefix + "PROVENANCE.json"); Require(provenance.SequenceEqual(File.ReadAllBytes(Path.Combine(repo, prefix + "PROVENANCE.json"))), "source provenance identical");
        var proof = JsonNode.Parse(provenance)!; Require((string?)proof["PackageSha256"] == OfficialHash, "provenance genuine package pin");
        foreach (var row in proof["Assets"]!.AsArray()) Require(Hash(Entry(zip, (string)row!["DistributedEntry"]!)) == (string)row["Sha256"]!, "provenance asset bytes");
        string[] notices = ["LICENSE.TXT", "PACKAGE.md", "PROVENANCE.json", "THIRD-PARTY-NOTICES.TXT"];
        Require(zip.Entries.Where(row => row.FullName.StartsWith(prefix, StringComparison.Ordinal) && !row.FullName.EndsWith('/')).Select(row => row.FullName).Order(StringComparer.Ordinal).SequenceEqual(notices.Select(name => prefix + name).Order(StringComparer.Ordinal)), "exact published four-entry third-party notice contract");
        foreach (var name in new[] { "THIRD-PARTY-NOTICES.TXT", "PACKAGE.md" }) Require(Entry(zip, prefix + name).SequenceEqual(Entry(official, name)), "upstream provenance asset " + name);
        var originalNuspec = proof["UpstreamEntries"]!.AsArray().Single(row => (string?)row!["OriginalEntry"] == "System.Windows.Extensions.nuspec")!;
        Require(Hash(Entry(official, "System.Windows.Extensions.nuspec")) == (string?)originalNuspec["Sha256"], "original official nuspec provenance; redistribution is not required");
        Require(Hash(Entry(zip, prefix + "LICENSE.TXT")) == "cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310", "full original MIT license");
    }

    private static bool IsInput(string path) => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".git" or "artifacts");
    private static Dictionary<string, string> Snapshot(string repo)
    {
        var roots = new[] { "src", "build", "third-party", "tools", "tests", "validation/SystemWindowsExtensionsPackageV208" };
        var files = roots.SelectMany(root => Directory.GetFiles(Path.Combine(repo, root), "*", SearchOption.AllDirectories)).Where(IsInput)
            .Concat(Directory.GetFiles(repo, "*", SearchOption.TopDirectoryOnly)).Order(StringComparer.Ordinal);
        return files.ToDictionary(path => Path.GetRelativePath(repo, path), Hash, StringComparer.Ordinal);
    }
    private static Dictionary<string, string> Fixture(string repo) => Directory.GetFiles(Path.Combine(repo, "validation/RibbonConsumerV350"), "*", SearchOption.AllDirectories).Where(IsInput).Order(StringComparer.Ordinal).ToDictionary(path => Path.GetRelativePath(repo, path), Hash, StringComparer.Ordinal);
    private static void Same(Dictionary<string, string> before, Dictionary<string, string> after, string description) => Require(before.Count == after.Count && before.All(pair => after.TryGetValue(pair.Key, out var value) && value == pair.Value), "immutable " + description + " changed");
    private static Artifact Proof(string dll, string source)
    {
        var pdb = Path.ChangeExtension(dll, ".pdb"); Require(File.Exists(dll) && File.Exists(pdb), "actual DLL and portable PDB required: " + dll);
        using var pe = new PEReader(File.OpenRead(dll)); var md = pe.GetMetadataReader();
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb)); var symbols = provider.GetMetadataReader();
        var id = symbols.DebugMetadataHeader!.Id.ToArray();
        var entries = pe.ReadDebugDirectory().Where(row => row.Type == DebugDirectoryEntryType.CodeView).ToArray(); Require(entries.Length == 1, "one CodeView entry");
        var cv = pe.ReadCodeViewDebugDirectoryData(entries[0]);
        Require(cv.Guid == new Guid(id[..16]) && cv.Age == 1 && entries[0].Stamp == BitConverter.ToUInt32(id, 16), "DLL/portable PDB identity pair");
        var documents = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var handle in symbols.Documents)
        {
            var document = symbols.GetDocument(handle); var name = symbols.GetString(document.Name);
            Require(Path.IsPathFullyQualified(name) && File.Exists(name), "PDB source document must exist locally: " + name);
            Require(symbols.GetGuid(document.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16"), "SHA256 source checksum");
            var expected = Convert.ToHexString(symbols.GetBlobBytes(document.Hash)).ToLowerInvariant(); Require(Hash(name) == expected, "compiled PDB source checksum: " + name); documents.Add(name, expected);
        }
        Require(documents.TryGetValue(source, out var checksum) && checksum == Hash(source), "PDB proves exact fixture Program source");
        return new Artifact(dll, Hash(dll), pdb, Hash(pdb), md.GetGuid(md.GetModuleDefinition().Mvid), documents);
    }
    private static object RibbonProducer(string repo, PackagePin ribbon)
    {
        var receipts = Path.Combine(repo, "artifacts/ribbon-package-feed-v337");
        string[] names = ["pack.log", "head-before.txt", "head-after.txt"];
        if (names.Any(name => !File.Exists(Path.Combine(receipts, name)))) return new { Status = "HOLD", Scope = "Completed V337 producer receipts were not available. No source-to-package provenance is inferred." };
        var before = File.ReadAllText(Path.Combine(receipts, "head-before.txt")).Trim(); var after = File.ReadAllText(Path.Combine(receipts, "head-after.txt")).Trim();
        Require(before == after && before.StartsWith("1df055c4", StringComparison.Ordinal), "producer's actual before/after HEAD baseline");
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["src/RPF.Ribbon/RibbonControlLength.cs"] = "5582aec75e6dfd90c8ba612de2a5a3fb03bce385d3488b5399bf2375972e5331",
            ["src/RPF.Ribbon/RibbonControlLengthConverter.cs"] = "939474e82713b85331c1dab4fce19533c23ddde09c6e879e567574b0371090e3",
            ["src/RPF.Ribbon/RibbonControlLengthUnitType.cs"] = "e58f0ebde6bf79086900ff74a686a72fa49bf6809f77c006215c20a6cc16e896"
        };
        var frozen = Path.Combine(repo, "docs/validation/ribbon-control-length-2026-10-17/inputs/scoped-sources.sha256");
        foreach (var pair in expected) Require(Hash(Path.Combine(repo, pair.Key)) == pair.Value && File.ReadAllLines(frozen).Contains(pair.Value + "  " + pair.Key, StringComparer.Ordinal), "reviewed three-source pin " + pair.Key);
        var artifacts = new List<Artifact>(); using var zip = ZipFile.OpenRead(ribbon.Path);
        foreach (var tfm in Frameworks)
        {
            var dll = Path.Combine(repo, "src/RPF.Ribbon/bin/Release", tfm, Ribbon); var proof = Proof(dll, Path.Combine(repo, "src/RPF.Ribbon/RibbonControlLength.cs"));
            Require(proof.Sha256 == Hash(Entry(zip, "lib/" + tfm + "/" + Ribbon)), "actual built Ribbon DLL equals packed bytes " + tfm);
            foreach (var pair in expected) Require(proof.SourceDocuments.TryGetValue(Path.Combine(repo, pair.Key), out var checksum) && checksum == pair.Value, "actual producer PDB proves reviewed source " + tfm + "/" + pair.Key);
            artifacts.Add(proof);
        }
        return new { Status = "RIBBON_PRODUCER_PROOF_PASS", BaselineHead = before, Version = ribbon.Version, ThreeReviewedSources = expected, FrozenSourceManifest = frozen, FrozenSourceManifestSha256 = Hash(frozen), RawPackReceipts = names.ToDictionary(name => Path.Combine(receipts, name), name => Hash(Path.Combine(receipts, name))), FourActualDllPdbPairs = artifacts, Scope = "Actual four-TFM Ribbon DLL/PDB-to-reviewed-source and package-byte proof with root pack receipts. No whole-product prepack inventory was captured or inferred." };
    }
    private static void RequireCentralPackageCohort(string repo, string feedVersion)
    {
        var packages = Path.Combine(repo, "Directory.Packages.props");
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[] { "msbuild", packages, "-nologo", "-getProperty:RPFPackageVersion" }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot evaluate root RPFPackageVersion.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(output, error);
        Require(process.ExitCode == 0, "Cannot evaluate root RPFPackageVersion before preparing consumer inputs: " + error.Result + output.Result);
        var centralVersion = output.Result.Trim();
        Require(centralVersion.Length > 0 && string.Equals(centralVersion, feedVersion, StringComparison.Ordinal),
            "Feed cohort '" + feedVersion + "' does not match root RPFPackageVersion '" + centralVersion + "'. Rebuild the complete package feed using the root cohort, or select the intended release cohort centrally with MinVerVersionOverride for both producer and driver. Per-project package versions and overrides are not supported.");
    }
    private static void Prepare(string[] args)
    {
        var repo = Absolute(args[1]); var feed = Absolute(args[2]); var version = args[3]; var work = Absolute(args[4]); var official = Absolute(args[5]);
        RequireCentralPackageCohort(repo, version);
        Require(!Directory.Exists(work) && !File.Exists(work), "fresh external evidence directory required");
        Require(!work.StartsWith(repo.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal), "evidence must be outside repository");
        Require(Hash(official) == OfficialHash, "fixed genuine original official package pin");
        using var original = ZipFile.OpenRead(official); var officialInfo = Identity(original);
        Require(officialInfo.Id == "System.Windows.Extensions" && officialInfo.Version == "10.0.13" && original.GetEntry(".signature.p7s") != null, "original signed official input; signer trust is separately verified by root");
        var files = Directory.GetFiles(feed, "*.nupkg", SearchOption.TopDirectoryOnly); Require(files.Length == 20, "complete feed must contain exactly twenty product nupkgs");
        var pins = new List<PackagePin>();
        foreach (var file in files)
        {
            using var zip = ZipFile.OpenRead(file); var info = Identity(zip);
            Require(Ids.Contains(info.Id, StringComparer.Ordinal) && pins.All(row => row.Id != info.Id) && info.Version == version, "exact unique known ID and aligned version: " + info.Id);
            pins.Add(new PackagePin(file, info.Id, info.Version, Hash(file)));
            if (info.Id == "RPF.Ribbon") foreach (var tfm in Frameworks) CheckRibbon(Entry(zip, "lib/" + tfm + "/" + Ribbon), tfm);
            if (info.Id == "RPF.System.Xaml") CheckXaml(zip, original, repo);
        }
        Require(pins.Count == 20 && Ids.All(id => pins.Any(pin => pin.Id == id)), "complete exact twenty-ID set");
        Directory.CreateDirectory(work);
        var sources = new XElement("packageSources", new XElement("clear"), new XElement("add", new XAttribute("key", "actual-rpf"), new XAttribute("value", feed)), new XElement("add", new XAttribute("key", "official"), new XAttribute("value", Path.GetDirectoryName(official)!)));
        var mappings = new XElement("packageSourceMapping", new XElement("packageSource", new XAttribute("key", "actual-rpf"), new XElement("package", new XAttribute("pattern", "RPF.*"))), new XElement("packageSource", new XAttribute("key", "official"), new XElement("package", new XAttribute("pattern", "System.Windows.Extensions"))));
        if (args.Length == 7)
        {
            var fallback = Absolute(args[6]); Require(Directory.Exists(fallback), "approved fallback directory required");
            sources.Add(new XElement("add", new XAttribute("key", "approved-toolchain"), new XAttribute("value", fallback)));
            mappings.Add(new XElement("packageSource", new XAttribute("key", "approved-toolchain"), new XElement("package", new XAttribute("pattern", "*"))));
        }
        sources.Add(new XElement("add", new XAttribute("key", "nuget.org"), new XAttribute("value", "https://api.nuget.org/v3/index.json")));
        mappings.Add(new XElement("packageSource", new XAttribute("key", "nuget.org"), new XElement("package", new XAttribute("pattern", "*"))));
        var config = Path.Combine(work, "NuGet.Config"); new XDocument(new XElement("configuration", sources, mappings)).Save(config);
        var driver = Proof(typeof(Driver).Assembly.Location, Path.Combine(repo, "validation/RibbonConsumerV350/Driver/Program.cs"));
        var sourcePins = Snapshot(repo);
        var producerSnapshot = Path.Combine(work, "producer-source-observation.json");
        Save(producerSnapshot, new { Status = "INSPECTION_TIME_OBSERVATION_ONLY", Version = version, SourcePins = sourcePins, RibbonProducer = RibbonProducer(repo, pins.Single(pin => pin.Id == "RPF.Ribbon")), Scope = "One-time mutable producer source observation; only the separate narrow RibbonProducer proof may establish producer provenance. This inventory is not an assertion that the observed whole tree produced the feed. Later checks read this frozen record, not mutable producer sources." });
        var context = new Context(repo, work, feed, version, config, Hash(config), official, Hash(official), Hash(producerSnapshot), sourcePins, Fixture(repo), pins.OrderBy(pin => pin.Id, StringComparer.Ordinal).ToArray(), driver, HashToolSnapshot());
        Save(Path.Combine(work, "context.json"), context);
        Save(Path.Combine(work, "prepare-receipt.json"), new { Status = "PREPARED", ProductAcceptance = "HOLD", ExactPackageCount = pins.Count, PackageIds = pins.Select(pin => pin.Id).Order(), FeedCopied = false, Packages = context.Packages, Driver = driver, Scope = "Immutable actual feed and source inspection only; no consumer compile/run is implied" });
        Console.WriteLine("PREPARED " + work);
    }
    private static Context Read(string path)
    {
        var work = Absolute(path); var context = JsonSerializer.Deserialize<Context>(File.ReadAllText(Path.Combine(work, "context.json")))!;
        Require(context.Work == work, "context location"); Guard(context); return context;
    }
    private static void Guard(Context c)
    {
        Same(c.HashToolPins, HashToolSnapshot(), "SDK-local NuGet hash tool assemblies");
        Require(Hash(Path.Combine(c.Work, "producer-source-observation.json")) == c.ProducerSnapshotSha256, "frozen producer source observation changed");
        Same(c.FixturePins, Fixture(c.Repo), "consumer/driver fixture inputs");
        Require(Hash(c.Config) == c.ConfigSha256 && Hash(c.Official) == c.OfficialSha256, "config/genuine original input");
        Require(Directory.GetFiles(c.Feed, "*.nupkg").Length == 20, "feed exact count changed");
        foreach (var pin in c.Packages) Require(Hash(pin.Path) == pin.Sha256, "feed input changed " + pin.Id);
        var proof = Proof(c.Driver.Path, Path.Combine(c.Repo, "validation/RibbonConsumerV350/Driver/Program.cs"));
        Require(proof.Sha256 == c.Driver.Sha256 && proof.PdbSha256 == c.Driver.PdbSha256 && proof.Mvid == c.Driver.Mvid, "compiled Driver inputs changed");
    }

    private static string Case(Context c, string name, string tfm, bool sdk, bool integrated, bool windows = false, bool negative = false)
    {
        RequireCentralPackageCohort(c.Repo, c.Version);
        Guard(c); var path = Path.Combine(c.Work, name + "-" + tfm); Require(!Directory.Exists(path), "case cannot be reused " + path); Directory.CreateDirectory(path);
        File.Copy(c.Config, Path.Combine(path, "NuGet.Config"));
        File.Copy(Path.Combine(c.Repo, "validation/RibbonConsumerV350/Consumer/Program.cs"), Path.Combine(path, "Program.cs"));
        new XDocument(new XElement("Project", new XElement("PropertyGroup", new XElement("DirectoryPackagesPropsPath", Path.Combine(c.Repo, "Directory.Packages.props"))))).Save(Path.Combine(path, "Directory.Build.props")); File.WriteAllText(Path.Combine(path, "Directory.Build.targets"), "<Project />");
        // The hyphenated key is intentional: NuGet's actual SDK resolver consumes this map.
        if (sdk) File.WriteAllText(Path.Combine(path, "global.json"), new JsonObject { ["msbuild-sdks"] = new JsonObject { ["RPF.Sdk"] = c.Version } }.ToJsonString(Json));
        var itemName = sdk ? "RPFPortablePackageReference" : "PackageReference";
        XElement Reference(string id) => new(itemName, new XAttribute("Include", id));
        var items = new XElement("ItemGroup", Reference("RPF.Ribbon"));
        if (integrated) { items.Add(Reference("RPF.System.Xaml")); items.Add(Reference("RPF.Wpf.Compatibility")); }
        if (negative) items.Add(new XElement("PackageReference", new XAttribute("Include", "System.Windows.Extensions")));
        var properties = new XElement("PropertyGroup",
            new XElement("OutputType", "Exe"), new XElement("AssemblyName", "V350.Consumer"), new XElement("TargetFramework", tfm + (windows ? "-windows" : "")),
            new XElement("ImplicitUsings", "enable"), new XElement("Nullable", "enable"), new XElement("LangVersion", "latest"), new XElement("DebugType", "portable"),
            new XElement("UseAppHost", "false"), new XElement("Deterministic", "true"), new XElement("EnableNETAnalyzers", "false"), new XElement("TreatWarningsAsErrors", "true"),
            new XElement("RPFVersion", c.Version), new XElement("RPFBackend", windows ? "WindowsWpf" : "Portable"), new XElement("EnableWindowsTargeting", "true"),
            new XElement("UseWPF", windows ? "true" : "false"), new XElement("DefineConstants", integrated ? "WITH_XAML" : ""), new XElement("RestorePackagesWithLockFile", "true"));
        var project = new XElement("Project", new XAttribute("Sdk", sdk ? "RPF.Sdk/" + c.Version : "Microsoft.NET.Sdk"), properties, items);
        project.Add(new XElement("Target", new XAttribute("Name", "V350Evaluation"),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/evaluation.txt"), new XAttribute("Lines", "Backend=$(RPFEffectiveBackend);RequestedBackend=$(RPFBackend);UseWPF=$(UseWPF);TFM=$(TargetFramework);PortableWpf=$(RPFPortableWpf)"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/packages-evaluated.txt"), new XAttribute("Lines", "@(PackageReference->'%(Identity)|%(Version)|%(VersionOverride)')"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/frameworks-evaluated.txt"), new XAttribute("Lines", "@(FrameworkReference->'%(Identity)')"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/imports.txt"), new XAttribute("Lines", "$(MSBuildAllProjects)"), new XAttribute("Overwrite", "true"))));
        project.Add(new XElement("Target", new XAttribute("Name", "V350CompilerReferences"), new XAttribute("BeforeTargets", "CoreCompile"),
            new XElement("ItemGroup",
                new XElement("ReferencePathWithRefAssemblies", new XAttribute("Update", "@(ReferencePathWithRefAssemblies)"), new XAttribute("Condition", "'%(ReferencePathWithRefAssemblies.Filename)' == 'System.Xaml'"), new XElement("Aliases", "canonical")),
                new XElement("ReferencePathWithRefAssemblies", new XAttribute("Update", "@(ReferencePathWithRefAssemblies)"), new XAttribute("Condition", "'%(ReferencePathWithRefAssemblies.Filename)' == 'System.Windows.Extensions'"), new XElement("Aliases", "global,canonical"))),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/compile-references.txt"), new XAttribute("Lines", "@(ReferencePathWithRefAssemblies->'%(FullPath)|%(NuGetPackageId)|%(NuGetPackageVersion)|%(Aliases)')"), new XAttribute("Overwrite", "true"))));
        if (negative) project.Add(new XElement("Target", new XAttribute("Name", "V350NegativeSentinel"), new XAttribute("BeforeTargets", "CoreCompile"), new XElement("Error", new XAttribute("Code", "V350ReachedCompiler"), new XAttribute("Text", "ownership policy did not reject the genuine mixed graph before compilation"))));
        new XDocument(project).Save(Path.Combine(path, "Consumer.csproj"));
        Save(Path.Combine(path, "case-inputs.json"), Directory.GetFiles(path).ToDictionary(file => Path.GetFileName(file), Hash));
        return path;
    }
    private static int Run(Context c, string path, string label, params string[] args)
    {
        var psi = new ProcessStartInfo("dotnet") { WorkingDirectory = path, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in args) psi.ArgumentList.Add(argument);
        psi.Environment["NUGET_PACKAGES"] = Path.Combine(c.Work, "packages"); psi.Environment["NUGET_HTTP_CACHE_PATH"] = Path.Combine(c.Work, "http-cache"); psi.Environment["NUGET_PLUGINS_CACHE_PATH"] = Path.Combine(c.Work, "plugins-cache");
        Save(Path.Combine(path, label + "-command.json"), new { Executable = psi.FileName, Arguments = args, WorkingDirectory = path, Packages = psi.Environment["NUGET_PACKAGES"], Config = c.Config });
        Console.WriteLine(label + " " + path);
        using var process = Process.Start(psi)!; var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync(); process.WaitForExit(); Task.WaitAll(stdout, stderr);
        File.WriteAllText(Path.Combine(path, label + ".log"), stdout.Result + stderr.Result); Console.Write(stdout.Result); Console.Error.Write(stderr.Result);
        Save(Path.Combine(path, label + "-exit.json"), new { process.ExitCode }); return process.ExitCode;
    }
    private static void Restore(Context c, string path)
    {
        Require(Run(c, path, "sdk-version", "--version") == 0, "actual SDK identity");
        Require(Run(c, path, "evaluate", "msbuild", "Consumer.csproj", "-t:V350Evaluation", "-nologo") == 0, "actual project evaluation");
        Require(Run(c, path, "restore", "restore", "Consumer.csproj", "--configfile", c.Config, "--force", "--no-cache", "--disable-parallel", "-p:NuGetAudit=false") == 0, "actual uncached restore");
    }
    private static List<Asset> Assets(JsonObject target, string filename)
    {
        var rows = new List<Asset>();
        foreach (var library in target) foreach (var kind in new[] { "compile", "runtime", "runtimeTargets" })
            if (library.Value?[kind] is JsonObject values) foreach (var asset in values) if (Path.GetFileName(asset.Key).Equals(filename, StringComparison.OrdinalIgnoreCase)) rows.Add(new Asset(library.Key, kind, asset.Key));
        return rows;
    }
    private static string Restored(Context c, string id, string version) => Path.Combine(c.Work, "packages", id.ToLowerInvariant(), version.ToLowerInvariant());
    private static PackageOriginProof PackageOrigin(Context c, string id, string version, string? sha512)
    {
        var directory = Restored(c, id, version); var file = Path.Combine(directory, id.ToLowerInvariant() + "." + version.ToLowerInvariant() + ".nupkg");
        Require(File.Exists(file), "restored package archive required " + id);
        var hashes = ReadPackageHashes(file);
        Require(File.ReadAllText(file + ".sha512").Trim() == hashes.ArchiveSha512, "raw archive/cache SHA512 " + id);
        var origin = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, ".nupkg.metadata")))!; var source = (string?)origin["source"];
        Require((string?)origin["contentHash"] == hashes.ContentSha512 && (sha512 == null || sha512 == hashes.ContentSha512), "independently recomputed archive content/metadata/assets SHA512 " + id);
        Require(!string.IsNullOrEmpty(source), "NuGet source receipt required " + id);
        string? sourceArchive = null;
        if (id.StartsWith("RPF.", StringComparison.Ordinal))
        {
            var pin = c.Packages.Single(row => row.Id == id); Require(version == c.Version && Hash(file) == pin.Sha256 && Path.GetFullPath(source!).TrimEnd(Path.DirectorySeparatorChar) == c.Feed.TrimEnd(Path.DirectorySeparatorChar), "actual immutable local feed origin " + id);
            sourceArchive = pin.Path;
        }
        else if (id == "System.Windows.Extensions")
        {
            Require(version == "10.0.13" && Hash(file) == OfficialHash && Path.GetFullPath(source!).TrimEnd(Path.DirectorySeparatorChar) == Path.GetDirectoryName(c.Official)!.TrimEnd(Path.DirectorySeparatorChar), "genuine competing official package origin");
            sourceArchive = c.Official;
        }
        else
        {
            var config = XDocument.Load(c.Config); var allowed = config.Descendants("packageSources").Elements("add").Where(row => (string?)row.Attribute("key") is "approved-toolchain" or "nuget.org").Select(row => (string)row.Attribute("value")!).ToArray();
            Require(allowed.Contains(source!, StringComparer.Ordinal), "approved external dependency origin " + id);
            if (Path.IsPathFullyQualified(source!))
            {
                var filename = Path.GetFileName(file);
                var candidates = new[] { Path.Combine(source!, filename), Path.Combine(source!, id.ToLowerInvariant(), version.ToLowerInvariant(), filename) }.Where(File.Exists).ToArray();
                Require(candidates.Length > 0 && candidates.All(candidate => Hash(candidate) == hashes.Sha256), "actual approved local source archive bytes " + id);
                sourceArchive = candidates[0];
            }
        }
        using var archive = ZipFile.OpenRead(file);
        foreach (var entry in archive.Entries.Where(row => !row.FullName.EndsWith('/') && !row.FullName.StartsWith("_rels/", StringComparison.Ordinal) && !row.FullName.StartsWith("package/", StringComparison.Ordinal) && row.FullName != "[Content_Types].xml" && row.FullName != ".signature.p7s" && !row.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase)))
        {
            var extracted = Path.GetFullPath(Path.Combine(directory, entry.FullName)); Require(extracted.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal), "package path traversal rejected");
            Require(File.Exists(extracted) && Hash(extracted) == Hash(Entry(archive, entry.FullName)), "extracted actual package asset equals archive: " + id + "/" + entry.FullName);
        }
        return new PackageOriginProof(id + "/" + version, sha512, hashes, origin, sourceArchive, sourceArchive == null ? null : Hash(sourceArchive));
    }
    private static Dictionary<string, string> ResolvedSnapshot(IEnumerable<string> directories) => directories.SelectMany(directory => Directory.GetFiles(directory, "*", SearchOption.AllDirectories)).Order(StringComparer.Ordinal).ToDictionary(path => path, Hash, StringComparer.Ordinal);
    private static void FreezeResolved(Context c, string path, bool sdk)
    {
        var directories = new List<string>(); var assetsPath = Path.Combine(path, "obj/project.assets.json");
        var origins = new List<PackageOriginProof>();
        if (File.Exists(assetsPath))
        {
            var assets = JsonNode.Parse(File.ReadAllText(assetsPath))!;
            foreach (var library in assets["libraries"]!.AsObject())
            {
                var split = library.Key.LastIndexOf('/'); var id = library.Key[..split]; var version = library.Key[(split + 1)..];
                origins.Add(PackageOrigin(c, id, version, (string)library.Value!["sha512"]!)); directories.Add(Restored(c, id, version));
            }
        }
        if (sdk)
        {
            origins.Add(PackageOrigin(c, "RPF.Sdk", c.Version, null));
            directories.Add(Restored(c, "RPF.Sdk", c.Version));
        }
        Save(Path.Combine(path, "resolved-packages.json"), origins);
        var selected = directories.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        Save(Path.Combine(path, "resolved-inputs.json"), new ResolvedInputs(selected, ResolvedSnapshot(selected)));
    }
    private static void CheckCase(string path)
    {
        var inputs = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(path, "case-inputs.json")))!;
        foreach (var pair in inputs) Require(Hash(Path.Combine(path, pair.Key)) == pair.Value, "frozen external consumer source/build config changed " + pair.Key);
        var resolved = JsonSerializer.Deserialize<ResolvedInputs>(File.ReadAllText(Path.Combine(path, "resolved-inputs.json")))!;
        Same(resolved.Files, ResolvedSnapshot(resolved.Directories), "actual resolved package cache inputs");
    }
    private static JsonObject Graph(Context c, string path, string tfm, bool integrated)
    {
        var assets = JsonNode.Parse(File.ReadAllText(Path.Combine(path, "obj/project.assets.json")))!;
        var origins = new List<PackageOriginProof>();
        foreach (var library in assets["libraries"]!.AsObject())
        {
            Require((string?)library.Value?["type"] == "package", "no project-reference substitution " + library.Key);
            var split = library.Key.LastIndexOf('/'); origins.Add(PackageOrigin(c, library.Key[..split], library.Key[(split + 1)..], (string)library.Value!["sha512"]!));
        }
        var target = assets["targets"]![tfm]!.AsObject();
        var ribbon = Assets(target, Ribbon); Require(ribbon.Count == 2 && ribbon.All(row => row.Library == "RPF.Ribbon/" + c.Version && row.Path == "lib/" + tfm + "/" + Ribbon) && ribbon.Select(row => row.Kind).Order().SequenceEqual(new[] { "compile", "runtime" }), "one exact canonical Ribbon compile/runtime selection");
        foreach (var library in target) Require(!library.Key.StartsWith("System.Drawing.Common/", StringComparison.Ordinal) && !library.Key.StartsWith("System.Windows.Extensions/", StringComparison.Ordinal) && !library.Key.Contains("ExtensionsOwner", StringComparison.Ordinal) && !library.Key.StartsWith("RPF.System.Xaml.Build/", StringComparison.Ordinal), "private/native/competing Extensions graph leak " + library.Key);
        Require(!File.ReadAllText(Path.Combine(path, "frameworks-evaluated.txt")).Contains("WindowsDesktop", StringComparison.Ordinal), "no native WindowsWpf framework leak");
        if (integrated)
        {
            var rows = Assets(target, Extensions); Require(rows.Count == 2 && rows.All(row => row.Library == "RPF.System.Xaml/" + c.Version && row.Path == "lib/" + tfm + "/" + Extensions) && rows.Select(row => row.Kind).Order().SequenceEqual(new[] { "compile", "runtime" }), "one exact normal genuine Extensions compile/runtime provider");
            CheckForwarder(File.ReadAllBytes(Path.Combine(Restored(c, "RPF.System.Xaml", c.Version), "lib", tfm, "System.Xaml.dll")), tfm);
        }
        Save(Path.Combine(path, "resolved-packages.json"), origins);
        return target;
    }
    private static void SdkProof(Context c, string path, bool windows)
    {
        var directory = Restored(c, "RPF.Sdk", c.Version); var nupkg = Path.Combine(directory, "rpf.sdk." + c.Version.ToLowerInvariant() + ".nupkg");
        var origin = PackageOrigin(c, "RPF.Sdk", c.Version, null);
        var evaluated = File.ReadAllLines(Path.Combine(path, "packages-evaluated.txt"));
        if (windows)
        {
            Require(!evaluated.Any(row => row.StartsWith("RPF.Ribbon|", StringComparison.Ordinal) || row.StartsWith("RPF.System.Xaml|", StringComparison.Ordinal) || row.StartsWith("RPF.Wpf.Compatibility|", StringComparison.Ordinal)), "WindowsWpf excludes all portable-only package items");
            Require(File.ReadAllText(Path.Combine(path, "evaluation.txt")).Contains("Backend=WindowsWpf", StringComparison.Ordinal), "real SDK WindowsWpf selection");
        }
        else
        {
            Require(evaluated.Single(row => row.StartsWith("RPF.Ribbon|", StringComparison.Ordinal)) == "RPF.Ribbon||", "shared central package version preserved through actual RPFPortablePackageReference conversion");
            Require(File.ReadAllText(Path.Combine(path, "evaluation.txt")).Contains("Backend=Portable", StringComparison.Ordinal), "real SDK Portable selection");
        }
        Require(Run(c, path, "preprocess", "msbuild", "Consumer.csproj", "-nologo", "-preprocess:" + Path.Combine(path, "expanded-project.xml")) == 0, "actual SDK import preprocessing");
        var expanded = File.ReadAllText(Path.Combine(path, "expanded-project.xml"));
        Require(expanded.Contains(Path.Combine(directory, "Sdk", "Sdk.props"), StringComparison.OrdinalIgnoreCase) && expanded.Contains(Path.Combine(directory, "Sdk", "Sdk.targets"), StringComparison.OrdinalIgnoreCase), "actual immutable RPF.Sdk props and targets imports");
        Save(Path.Combine(path, "sdk-origin.json"), new { Id = "RPF.Sdk", Version = c.Version, Path = directory, Sha256 = Hash(nupkg), Origin = origin, EvaluationOnly = windows });
    }
    private static void Output(Context c, string path, string directory, string tfm, bool integrated)
    {
        using var zip = ZipFile.OpenRead(c.Packages.Single(row => row.Id == "RPF.Ribbon").Path); var selected = Entry(zip, "lib/" + tfm + "/" + Ribbon);
        var dll = Path.Combine(directory, Ribbon); Require(Directory.GetFiles(directory, Ribbon, SearchOption.AllDirectories).SequenceEqual(new[] { dll }) && Hash(dll) == Hash(selected), "one copied exact package Ribbon DLL");
        CheckRibbon(File.ReadAllBytes(dll), tfm); Require(AssemblyName.GetAssemblyName(dll).FullName == RibbonIdentity, "physical canonical full identity");
        var refs = File.ReadAllLines(Path.Combine(path, "compile-references.txt")); var ribbonRefs = refs.Where(row => Path.GetFileName(row.Split('|')[0]) == Ribbon).ToArray();
        Require(ribbonRefs.Length == 1 && Hash(ribbonRefs[0].Split('|')[0]) == Hash(selected), "one actual compiler Ribbon reference");
        var deps = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "V350.Consumer.deps.json")))!; var target = deps["targets"]![(string)deps["runtimeTarget"]!["name"]!]!.AsObject();
        var rows = Assets(target, Ribbon); Require(rows.Count == 1 && rows[0] == new Asset("RPF.Ribbon/" + c.Version, "runtime", "lib/" + tfm + "/" + Ribbon) && (string?)deps["libraries"]![rows[0].Library]!["type"] == "package", "actual deps exact Ribbon package runtime entry");
        if (integrated)
        {
            var owned = Path.Combine(directory, Extensions); Require(Directory.GetFiles(directory, Extensions, SearchOption.AllDirectories).SequenceEqual(new[] { owned }) && Hash(owned) == Approved(tfm), "one genuine approved Extensions output");
            var providers = Assets(target, Extensions); Require(providers.Count == 1 && providers[0] == new Asset("RPF.System.Xaml/" + c.Version, "runtime", "lib/" + tfm + "/" + Extensions), "actual deps exact genuine Extensions owner");
            var ownerRefs = refs.Where(row => Path.GetFileName(row.Split('|')[0]) == Extensions).ToArray(); Require(ownerRefs.Length == 1 && Hash(ownerRefs[0].Split('|')[0]) == Approved(tfm), "single genuine compiler Extensions owner");
            var xamlRefs = refs.Where(row => Path.GetFileName(row.Split('|')[0]) == "System.Xaml.dll").ToArray();
            Require(xamlRefs.Length == 1 && xamlRefs[0].Split('|').Last() == "canonical" && ownerRefs[0].Split('|').Last() == "global,canonical" &&
                refs.Where(row => row.Split('|').Last().Split(',').Contains("canonical", StringComparer.Ordinal)).Order(StringComparer.Ordinal)
                    .SequenceEqual(new[] { xamlRefs[0], ownerRefs[0] }.Order(StringComparer.Ordinal)),
                "canonical alias belongs exactly to System.Xaml and its single genuine Extensions owner; genuine owner remains global");
            CheckForwarder(File.ReadAllBytes(Path.Combine(directory, "System.Xaml.dll")), tfm);
        }
        var proof = Proof(Path.Combine(directory, "V350.Consumer.dll"), Path.Combine(path, "Program.cs")); Save(Path.Combine(directory, "compiled-source-proof.json"), proof);
        Require(Run(c, path, Path.GetFileName(directory) + "-run", Path.Combine(directory, "V350.Consumer.dll"), Hash(selected), Mvid(selected).ToString(), Path.Combine(directory, "runtime-receipt.json")) == 0, "actual public consumer run " + tfm);
        var runtime = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "runtime-receipt.json")))!;
        Require((string?)runtime["Status"] == "PASS" && (string?)runtime["Sha256"] == Hash(selected) && Guid.Parse((string)runtime["Mvid"]!) == Mvid(selected), "runtime observed exact selected package DLL");
        if (integrated)
        {
            using var compatibility = ZipFile.OpenRead(c.Packages.Single(row => row.Id == "RPF.Wpf.Compatibility").Path);
            var bytes = Entry(compatibility, "lib/" + tfm + "/RPF.Wpf.Compatibility.dll");
            Require((string?)runtime["Compatibility"]?["Sha256"] == Hash(bytes) && Guid.Parse((string)runtime["Compatibility"]!["Mvid"]!) == Mvid(bytes), "runtime Compatibility public type resolves to actual selected package DLL");
        }
        Save(Path.Combine(directory, "output-receipt.json"), new { Status = "PASS", Executed = true, Target = tfm, RibbonSha256 = Hash(selected), RibbonMvid = Mvid(selected), CompiledSource = proof, DepsSha256 = Hash(Path.Combine(directory, "V350.Consumer.deps.json")) });
    }
    private static void Positive(Context c, string[] frameworks, string[] modes)
    {
        foreach (var tfm in frameworks) foreach (var mode in modes)
        {
            var sdk = mode.StartsWith("sdk", StringComparison.Ordinal); var integrated = mode.EndsWith("integrated", StringComparison.Ordinal); var path = Case(c, mode, tfm, sdk, integrated);
            Restore(c, path); if (sdk) SdkProof(c, path, false); Graph(c, path, tfm, integrated); FreezeResolved(c, path, sdk); CheckCase(path);
            Require(Run(c, path, "build", "build", "Consumer.csproj", "--no-restore", "-c", "Release", "-m:1", "-p:UseSharedCompilation=false", "--disable-build-servers", "-bl:build.binlog") == 0, "actual consumer compile");
            var output = Path.Combine(path, "bin/Release", tfm); Output(c, path, output, tfm, integrated);
            Require(Run(c, path, "publish", "publish", "Consumer.csproj", "--no-restore", "--no-build", "-c", "Release", "-o", Path.Combine(path, "publish"), "-bl:publish.binlog") == 0, "actual consumer publish");
            Output(c, path, Path.Combine(path, "publish"), tfm, integrated); CheckCase(path); Guard(c);
            Save(Path.Combine(path, "receipt.json"), new { Status = "PASS", Target = tfm, Mode = mode, ActualBuild = true, ActualRun = true, ActualPublishRun = true, Scope = "External actual package consumer only; whole SDK module and native Windows runtime are separate gates" });
        }
    }
    private static void Negative(Context c, string[] frameworks)
    {
        foreach (var tfm in frameworks)
        {
            var path = Case(c, "genuine-official-conflict", tfm, false, true, negative: true); Restore(c, path); FreezeResolved(c, path, false); CheckCase(path);
            var assets = JsonNode.Parse(File.ReadAllText(Path.Combine(path, "obj/project.assets.json")))!; var rows = Assets(assets["targets"]![tfm]!.AsObject(), Extensions);
            Require(rows.Any(row => row.Library == "RPF.System.Xaml/" + c.Version) && rows.Any(row => row.Library == "System.Windows.Extensions/10.0.13"), "real restored two-provider graph");
            Require(Hash(Path.Combine(Restored(c, "System.Windows.Extensions", "10.0.13"), "system.windows.extensions.10.0.13.nupkg")) == OfficialHash, "competing original genuine official package");
            var exit = Run(c, path, "build", "build", "Consumer.csproj", "--no-restore", "-c", "Release", "-m:1", "-p:UseSharedCompilation=false", "--disable-build-servers", "-bl:build.binlog");
            var log = File.ReadAllText(Path.Combine(path, "build.log"));
            Require(exit != 0 && log.Contains("error RPF0011", StringComparison.Ordinal) && log.Contains("System.Windows.Extensions", StringComparison.Ordinal) && !log.Contains("V350ReachedCompiler", StringComparison.Ordinal) && !log.Contains("error CS", StringComparison.Ordinal) && !log.Contains("MSB4062", StringComparison.Ordinal), "actual ownership policy rejects before compiler");
            CheckCase(path); Guard(c); Save(Path.Combine(path, "receipt.json"), new { Status = "EXPECTED_OWNERSHIP_REJECTION", Target = tfm, OfficialSha256 = OfficialHash, Executed = false, CompilerReached = false });
        }
    }
    private static void Windows(Context c, string[] frameworks)
    {
        foreach (var tfm in frameworks)
        {
            var path = Case(c, "windows-evaluation", tfm, true, true, windows: true);
            Require(Run(c, path, "evaluate", "msbuild", "Consumer.csproj", "-t:V350Evaluation", "-nologo") == 0, "actual packaged SDK WindowsWpf evaluation");
            SdkProof(c, path, true); FreezeResolved(c, path, true); CheckCase(path); Guard(c);
            Save(Path.Combine(path, "receipt.json"), new { Status = "EVALUATED_ONLY", Target = tfm + "-windows", Backend = "WindowsWpf", PortableRibbonSelected = false, Compiled = false, Executed = false, ProductAcceptance = "HOLD", Scope = "Actual SDK package evaluation proves item/backend isolation only. Native WindowsWpf compilation, design time and execution require a Windows host." });
        }
    }
    private static void Globals(Context c, string[] frameworks)
    {
        foreach (var tfm in frameworks)
        {
            var path = Case(c, "portable-global-evaluation", tfm, true, true);
            string[] globals = ["-p:TargetFramework=" + tfm + "-windows", "-p:UseWPF=true", "-p:RPFBackend=Portable"];
            Require(Run(c, path, "evaluate", ["msbuild", "Consumer.csproj", "-t:V350Evaluation", "-nologo", .. globals]) == 0, "actual SDK evaluation with command-line global properties");
            var properties = File.ReadAllLines(Path.Combine(path, "evaluation.txt"));
            Require(properties.Contains("Backend=Portable", StringComparer.Ordinal) && properties.Contains("TFM=" + tfm, StringComparer.Ordinal) && properties.Contains("PortableWpf=true", StringComparer.Ordinal), "actual SDK normalizes global Windows TFM to portable bare TFM");
            Require(!File.ReadAllText(Path.Combine(path, "frameworks-evaluated.txt")).Contains("WindowsDesktop", StringComparison.Ordinal), "portable global-property graph excludes native WPF framework");
            Save(Path.Combine(path, "sdk-origin.json"), PackageOrigin(c, "RPF.Sdk", c.Version, null));
            Require(File.ReadAllLines(Path.Combine(path, "packages-evaluated.txt")).Single(row => row.StartsWith("RPF.Ribbon|", StringComparison.Ordinal)) == "RPF.Ribbon||", "global-property evaluation retains central portable Ribbon version");
            FreezeResolved(c, path, true); CheckCase(path); Guard(c);
            Save(Path.Combine(path, "receipt.json"), new { Status = "EVALUATED_ONLY", OriginalGlobalTarget = tfm + "-windows", EffectiveTarget = tfm, Backend = "Portable", PortableWpf = true, Compiled = false, Executed = false, ProductAcceptance = "HOLD", Scope = "Actual SDK command-line global-property normalization and item/framework isolation. Regular portable package consumers compile separately; this WPF/bootstrap graph is evaluation-only." });
        }
    }
    private static void Post(Context c)
    {
        var results = Directory.GetFiles(c.Work, "receipt.json", SearchOption.AllDirectories).Select(path => new { Path = path, Receipt = JsonNode.Parse(File.ReadAllText(path)) }).ToArray();
        foreach (var file in Directory.GetFiles(c.Work, "resolved-inputs.json", SearchOption.AllDirectories)) CheckCase(Path.GetDirectoryName(file)!);
        foreach (var file in Directory.GetFiles(c.Work, "compiled-source-proof.json", SearchOption.AllDirectories))
        {
            var prior = JsonSerializer.Deserialize<Artifact>(File.ReadAllText(file))!; var source = prior.SourceDocuments.Keys.Single(path => path.EndsWith(Path.DirectorySeparatorChar + "Program.cs", StringComparison.Ordinal)); var actual = Proof(prior.Path, source);
            Require(actual.Sha256 == prior.Sha256 && actual.PdbSha256 == prior.PdbSha256 && actual.Mvid == prior.Mvid, "compiled consumer changed after execution");
        }
        string[] modes = ["direct", "direct-integrated", "sdk", "sdk-integrated"];
        var required = Frameworks.SelectMany(tfm => modes.Select(mode => mode + "-" + tfm).Concat(new[] { "genuine-official-conflict-" + tfm, "windows-evaluation-" + tfm, "portable-global-evaluation-" + tfm })).ToArray();
        var missing = required.Where(name => !File.Exists(Path.Combine(c.Work, name, "receipt.json"))).ToArray();
        Guard(c); Save(Path.Combine(c.Work, "post-inputs.json"), new { Status = "IMMUTABLE_INPUTS_PASS", MatrixStatus = missing.Length == 0 ? "COMPLETE_28_CASE_PROFILE" : "HOLD_MISSING_CASES", RequiredCaseCount = required.Length, CompletedCaseCount = required.Length - missing.Length, MissingCases = missing, ExactProductPackageCount = c.Packages.Length, ProductAcceptance = "HOLD", c.Packages, FrozenProducerSourceObservation = c.SourcePins, ProducerObservationSha256 = c.ProducerSnapshotSha256, FixturePins = Fixture(c.Repo), Results = results, Scope = "Guards frozen producer observation, actual feed and consumer inputs; mutable current product sources are not consumer inputs or pack provenance. Preserves each actual result without upgrading absent consumer, native Windows, whole SDK suite, signing or release evidence." });
    }
}
