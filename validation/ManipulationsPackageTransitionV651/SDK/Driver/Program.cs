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
    private const string Product = "System.Windows.Input.Manipulations.dll";
    private const string ProductId = "RPF.Input.Manipulations";
    private const string ProductType = "System.Windows.Input.Manipulations.Manipulator2D";
    private const string ProductIdentity = "System.Windows.Input.Manipulations, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
    private const string EcmaKey = "00000000000000000400000000000000";
    private const string ReviewedSourceSha256 = "16c1adc7b9d3405280bf98cb6bb05dac907643cbe4ab61b6be197bad1e381326";
    private static readonly string[] PublicTypes = ["System.Windows.Input.Manipulations.InertiaExpansionBehavior2D", "System.Windows.Input.Manipulations.InertiaParameters2D", "System.Windows.Input.Manipulations.InertiaProcessor2D", "System.Windows.Input.Manipulations.InertiaRotationBehavior2D", "System.Windows.Input.Manipulations.InertiaTranslationBehavior2D", "System.Windows.Input.Manipulations.Manipulation2DCompletedEventArgs", "System.Windows.Input.Manipulations.Manipulation2DDeltaEventArgs", "System.Windows.Input.Manipulations.Manipulation2DStartedEventArgs", "System.Windows.Input.Manipulations.ManipulationDelta2D", "System.Windows.Input.Manipulations.ManipulationParameters2D", "System.Windows.Input.Manipulations.ManipulationPivot2D", "System.Windows.Input.Manipulations.ManipulationProcessor2D", "System.Windows.Input.Manipulations.ManipulationVelocities2D", "System.Windows.Input.Manipulations.Manipulations2D", "System.Windows.Input.Manipulations.Manipulator2D"];
    private static readonly string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private static readonly string[] PositiveModes = ["direct", "sdk-version", "sdk-cpm"];
    private static readonly string[] EvaluationModes = ["portable", "windows", "globals"];
    // Independent expected set: the completed cohort must have exactly these distinct IDs.
    private static readonly string[] Ids = ["RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Linux.DBus", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Browser.Servo", "RPF.Sdk", "RPF.Ribbon", "RPF.Input.Manipulations"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private sealed record PackagePin(string Path, string Id, string Version, string Sha256);
    private sealed record Artifact(string Path, string Sha256, string Pdb, string PdbSha256, Guid Mvid, Dictionary<string, string> SourceDocuments);
    private sealed record ProducerInput(string TargetFramework, string AssemblyPath, string AssemblySha256, string PdbSha256);
    private sealed record ProducerManifest(string Source, string SourceSha256, ProducerInput[] Artifacts);
    private sealed record Context(string Repo, string Work, string Feed, string Version, string Config, string ConfigSha256, string ProducerProofSha256, Dictionary<string, string> FixturePins, PackagePin[] Packages, Artifact Driver, Dictionary<string, string> HashToolPins);
    private sealed record Asset(string Library, string Kind, string Path);
    private sealed record ResolvedInputs(string[] Directories, Dictionary<string, string> Files);
    private sealed record PackageHashes(string Archive, string Sha256, string ArchiveSha512, string ContentSha512);
    private sealed record PackageOriginProof(string Library, string? Sha512, PackageHashes Hashes, JsonNode Metadata, string? SourceArchive, string? SourceArchiveSha256);

    internal static int MainEntry(string[] args)
    {
        try
        {
            Require(args.Length > 0, "prepare REPO FEED VERSION NEW_WORK PRODUCER_MANIFEST [APPROVED_FALLBACK] | positive WORK [TFM_CSV] [MODE_CSV] | evaluate WORK [TFM_CSV] [MODE_CSV] | post WORK | hash-probe ARCHIVE_OR_DIRECTORY | product-probe DLL TFM");
            switch (args[0])
            {
                case "prepare": Require(args.Length is 6 or 7, "prepare arguments"); Prepare(args); break;
                case "positive": Require(args.Length is >= 2 and <= 4, "positive arguments"); Positive(Read(args[1]), Select(args, 2, Frameworks), Select(args, 3, PositiveModes)); break;
                case "evaluate": Require(args.Length is >= 2 and <= 4, "evaluate arguments"); Evaluate(Read(args[1]), Select(args, 2, Frameworks), Select(args, 3, EvaluationModes)); break;
                case "post": Require(args.Length == 2, "post arguments"); Post(Read(args[1])); break;
                case "product-probe":
                    Require(args.Length == 3 && Frameworks.Contains(args[2], StringComparer.Ordinal), "product-probe DLL TFM");
                    CheckProduct(File.ReadAllBytes(Absolute(args[1])), args[2]);
                    Console.WriteLine("PRODUCT_METADATA_PASS"); break;
                case "hash-probe":
                    Require(args.Length == 2, "hash-probe ARCHIVE_OR_DIRECTORY");
                    var path = Absolute(args[1]);
                    var files = Directory.Exists(path) ? Directory.GetFiles(path, "*.nupkg", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray() : [path];
                    Require(files.Length > 0, "hash-probe archives required");
                    var hashes = files.Select(file =>
                    {
                        var result = ReadPackageHashes(file); var metadataPath = Path.Combine(Path.GetDirectoryName(file)!, ".nupkg.metadata");
                        if (File.Exists(file + ".sha512")) Require(File.ReadAllText(file + ".sha512").Trim() == result.ArchiveSha512, "probe raw archive hash");
                        if (File.Exists(metadataPath)) Require((string?)JsonNode.Parse(File.ReadAllText(metadataPath))!["contentHash"] == result.ContentSha512, "probe independent content hash");
                        return result;
                    }).ToArray();
                    Console.WriteLine(JsonSerializer.Serialize(new { HashToolPins = HashToolSnapshot(), Packages = hashes }, Json)); break;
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
    private static void Require(bool value, string message) { if (!value) throw new InvalidDataException("V389: " + message); }
    private static string Absolute(string path) { Require(Path.IsPathFullyQualified(path), "absolute path required: " + path); return Path.GetFullPath(path); }
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Hash(string path) => Hash(File.ReadAllBytes(path));
    private static PackageHashes ReadPackageHashes(string file)
    {
        using var reader = new PackageArchiveReader(file);
        // Public SDK-local NuGet API, no cached hash callback. Signed content hash differs from raw archive SHA512.
        return new PackageHashes(file, Hash(file), Convert.ToBase64String(SHA512.HashData(File.ReadAllBytes(file))), reader.GetContentHash(CancellationToken.None));
    }
    private static Dictionary<string, string> HashToolSnapshot() => Directory.GetFiles(Path.GetDirectoryName(typeof(Driver).Assembly.Location)!, "*.dll")
        .Where(path => Path.GetFileName(path).StartsWith("NuGet.", StringComparison.Ordinal) || Path.GetFileName(path) is "Newtonsoft.Json.dll" or "System.Security.Cryptography.Pkcs.dll")
        .Order(StringComparer.Ordinal).ToDictionary(path => path, Hash, StringComparer.Ordinal);
    private static void Save(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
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
        var values = new List<string>();
        foreach (var handle in md.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = md.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
            var member = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = md.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (md.GetString(type.Name) != "TargetFrameworkAttribute" || md.GetString(type.Namespace) != "System.Runtime.Versioning") continue;
            var blob = md.GetBlobReader(attribute.Value); Require(blob.ReadUInt16() == 1, "custom attribute prolog"); values.Add(blob.ReadSerializedString()!);
        }
        Require(values.Count == 1, "exactly one actual TargetFrameworkAttribute"); return values[0];
    }
    private static string? ExternallyVisibleName(MetadataReader md, TypeDefinitionHandle handle)
    {
        // Match GetExportedTypes: nested public visibility requires every declaring
        // type to be externally public too. Compiler-generated names have no special status.
        var names = new List<string>();
        var seen = new HashSet<TypeDefinitionHandle>();
        while (!handle.IsNil)
        {
            Require(seen.Count < md.TypeDefinitions.Count && seen.Add(handle), "invalid declaring-type chain");
            var row = md.GetTypeDefinition(handle);
            var parent = row.GetDeclaringType();
            var visibility = row.Attributes & TypeAttributes.VisibilityMask;
            names.Add(md.GetString(row.Name));
            if (parent.IsNil)
            {
                Require(visibility is TypeAttributes.Public or TypeAttributes.NotPublic, "nested visibility without declaring type");
                if (visibility != TypeAttributes.Public) return null;
                names.Reverse();
                var ns = md.GetString(row.Namespace);
                return (ns.Length == 0 ? "" : ns + ".") + string.Join("+", names);
            }
            Require(visibility is not TypeAttributes.Public and not TypeAttributes.NotPublic, "top-level visibility with declaring type");
            if (visibility != TypeAttributes.NestedPublic) return null;
            handle = parent;
        }
        throw new InvalidDataException("missing declaring type");
    }
    private static void CheckProduct(byte[] bytes, string tfm)
    {
        using var pe = new PEReader(new MemoryStream(bytes)); var md = pe.GetMetadataReader(); var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "System.Windows.Input.Manipulations" && assembly.Version == new Version(10, 0, 0, 0) && md.GetString(assembly.Culture).Length == 0, "canonical name/version/neutral culture");
        Require(Convert.ToHexString(md.GetBlobBytes(assembly.PublicKey)) == EcmaKey && (assembly.Flags & AssemblyFlags.PublicKey) != 0, "complete canonical ECMA public key");
        Require(Target(md) == ".NETCoreApp,Version=v" + tfm[3..], "actual product target " + tfm);
        var types = md.TypeDefinitions.Select(handle => ExternallyVisibleName(md, handle)).Where(name => name is not null).Order(StringComparer.Ordinal).ToArray();
        Require(types.SequenceEqual(PublicTypes.Order(StringComparer.Ordinal)), "exact fifteen-type API; actual: " + string.Join(", ", types));
        var type = md.TypeDefinitions.Select(md.GetTypeDefinition).Single(row => md.GetString(row.Namespace) + "." + md.GetString(row.Name) == ProductType);
        string[] expectedMethods = [".ctor", "Equals", "GetHashCode", "get_Id", "get_X", "get_Y", "op_Equality", "op_Inequality", "set_Id", "set_X", "set_Y"];
        Require(type.GetMethods().Select(md.GetMethodDefinition).Where(row => (row.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public).Select(row => md.GetString(row.Name)).Order().SequenceEqual(expectedMethods.Order()), "exact eleven public methods plus three properties");
        Require(type.GetProperties().Select(md.GetPropertyDefinition).Select(row => md.GetString(row.Name)).Order().SequenceEqual(new[] { "Id", "X", "Y" }), "exact three public properties");
        Require(type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "canonical value has no interfaces/generic parameters");
        string[] bcl = ["System.Collections", "System.Linq", "System.Threading", "System.Runtime", "System.Diagnostics.Debug", "System.Runtime.Extensions", "System.Private.CoreLib", "mscorlib", "netstandard"];
        Require(md.AssemblyReferences.Select(md.GetAssemblyReference).All(row => bcl.Contains(md.GetString(row.Name), StringComparer.Ordinal)), "product references BCL only; no presentation, Xaml, UI or native dependency");
        Require(md.MethodDefinitions.Select(md.GetMethodDefinition).All(row => (row.Attributes & MethodAttributes.PinvokeImpl) == 0), "no product PInvoke");
        Require(md.ExportedTypes.Count == 0, "no hidden forwarded product API");
    }
    private static bool IsInput(string path) => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".git" or "artifacts");
    private static Dictionary<string, string> Fixture(string repo) => Directory.GetFiles(Path.Combine(repo, "validation/ManipulationsPackageTransitionV651/SDK"), "*", SearchOption.AllDirectories).Where(IsInput).Order(StringComparer.Ordinal).ToDictionary(path => Path.GetRelativePath(repo, path), Hash, StringComparer.Ordinal);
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
    private static object Producer(string manifestPath, PackagePin package)
    {
        var manifest = JsonSerializer.Deserialize<ProducerManifest>(File.ReadAllText(manifestPath))!;
        var source = Absolute(manifest.Source);
        Require(source.EndsWith("/src/RPF.Input.Manipulations/Manipulator2D.cs", StringComparison.Ordinal) && manifest.SourceSha256 == ReviewedSourceSha256 && Hash(source) == ReviewedSourceSha256, "independent root-reviewed product source pin");
        Require(manifest.Artifacts.Length == 4 && manifest.Artifacts.Select(row => row.TargetFramework).Order().SequenceEqual(Frameworks.Order()), "four independent actual producer artifacts, one per TFM");
        var sourcePins = new Dictionary<string, string>(StringComparer.Ordinal) { ["InertiaExpansionBehavior2D.cs"] = "be95fe7f2e66d768a085afe00bc84c60d86d1d8728290b11b31fed4df664090d", ["InertiaParameters2D.cs"] = "4747042dbcf826a2767a9bd27c69dfff6e255db4f32dcd9634bb05558d3cedb1", ["InertiaProcessor2D.cs"] = "7ed38d6941e71d70d7aa28fd81f5a6b391d025e2ca34cbbf19605fda2a1a2da8", ["InertiaRotationBehavior2D.cs"] = "fd0162f1dd06c1db086f6e46a29b7c092433370db46aabb9eebb1788a360cf2d", ["InertiaTranslationBehavior2D.cs"] = "ffeae6e64ca81814fd8c3a21476fe06dbd890781be2ff6d0cdec38a62c326a37", ["InertiaValidation.cs"] = "44f3e36718d873705931990ce1bb9f53399632c3b2872134ce36b44c73c1932e", ["Lazy.cs"] = "9075eff38752001d98cb44d2c2873d47b00c8e52cc49e13d359e0605f6b36393", ["Manipulation2DCompletedEventArgs.cs"] = "b868238b3a18d43c9e92a2e988ab0cc77de87f3cdadb9b897ce35b177dceda6a", ["Manipulation2DDeltaEventArgs.cs"] = "ec52713a51414002f91d72b4b157114143a97677b16d01804adc5c940a9241fc", ["Manipulation2DStartedEventArgs.cs"] = "c89178cbbedd28ab438ec950565e5e04720beeeb66eb8a89beecdf120e0803c2", ["ManipulationDelta2D.cs"] = "aaebb8b5525cad129dfca8ec465756a4ee64985b8ff7b92ca53e8e46995a086a", ["ManipulationParameters2D.cs"] = "1797a2a8033aef370575830203bc7f50959a3bb9f782e36a97852ba947a9b344", ["ManipulationPivot2D.cs"] = "be03e101a0eb278bdac32c3a729527af88b2365d91e4616a5562c07651ed413c", ["ManipulationProcessor2D.cs"] = "eb9427a2263c5b83b666c41d695e5901d3159602bfd1c8f2cc55a87c9ebb0a59", ["ManipulationProcessorValidation.cs"] = "5c65cb2f552dc0991b0d323c644d24d75f829d1d201ebd20e0fecd1ef04cde04", ["ManipulationSequence.cs"] = "49ba8edf04572d6921789922137674c6103ddcd2e60c70fa3b4ebf32b71e6c67", ["ManipulationVelocities2D.cs"] = "7c5832a53fc8a84b992f35a343c5cd4bc21095659c979e89aadc01d9bcea3cad", ["Manipulations2D.cs"] = "86738b29c56bb9af59b6b0023822ffb1d1b819c2ad99e516bb59fe85496fc7f8", ["Manipulations2DExtensions.cs"] = "86650edea1e6bed34bc7dd098034175d7856d8bf657fe1a3705254f3d52add02", ["Manipulator2D.cs"] = "16c1adc7b9d3405280bf98cb6bb05dac907643cbe4ab61b6be197bad1e381326", ["PointF.cs"] = "f9d8ca2dc176542ce3e71e90530b78766ef3d6782fcced92b90263af19e45974", ["VectorF.cs"] = "480d4fce59f184d3e7f55efd381fc3689cfd64e620defbad88074f1392164066" }.ToDictionary(row => Path.Combine(Path.GetDirectoryName(source)!, row.Key), row => row.Value, StringComparer.Ordinal);
        Require(sourcePins.Count == 22 && sourcePins.All(row => Hash(row.Key) == row.Value), "reviewed whole 22-file producer source inventory");
        var proofs = new Dictionary<string, Artifact>(); using var zip = ZipFile.OpenRead(package.Path);
        foreach (var input in manifest.Artifacts)
        {
            var artifact = Proof(Absolute(input.AssemblyPath), source);
            Require(sourcePins.All(row => artifact.SourceDocuments.TryGetValue(row.Key, out var actual) && actual == row.Value), "all 22 producer source files in paired PDB");
            Require(artifact.Sha256 == input.AssemblySha256 && artifact.PdbSha256 == input.PdbSha256, "independent producer DLL/PDB pins " + input.TargetFramework);
            Require(artifact.Sha256 == Hash(Entry(zip, "lib/" + input.TargetFramework + "/" + Product)), "actual producer DLL equals actual nupkg entry " + input.TargetFramework);
            CheckProduct(File.ReadAllBytes(artifact.Path), input.TargetFramework); proofs.Add(input.TargetFramework, artifact);
        }
        return new { Status = "MANIPULATIONS_PRODUCER_PROOF_PASS", Manifest = manifestPath, ManifestSha256 = Hash(manifestPath), ManifestContent = manifest, FourActualDllPdbPairs = proofs, Scope = "Narrow actual four-TFM Manipulations DLL/PDB/source-SHA256 and actual nupkg-byte proof. No whole-product prepack source provenance is inferred." };
    }
    private static void PackageOwners(PackagePin[] packages)
    {
        foreach (var tfm in Frameworks)
        {
            var owners = new List<string>();
            foreach (var package in packages)
            {
                using var zip = ZipFile.OpenRead(package.Path);
                foreach (var entry in zip.Entries.Where(row => row.FullName.StartsWith("lib/" + tfm + "/", StringComparison.Ordinal) && row.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                {
                    using var pe = new PEReader(new MemoryStream(Entry(zip, entry.FullName)));
                    if (!pe.HasMetadata) continue;
                    var md = pe.GetMetadataReader();
                    foreach (var type in md.TypeDefinitions.Select(md.GetTypeDefinition).Where(row => (row.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public))
                        if (md.GetString(type.Namespace) + "." + md.GetString(type.Name) is var name && PublicTypes.Contains(name, StringComparer.Ordinal)) owners.Add(package.Id + "/" + entry.FullName);
                    Require(!md.ExportedTypes.Select(md.GetExportedType).Any(row => md.GetString(row.Namespace) + "." + md.GetString(row.Name) is var name && PublicTypes.Contains(name, StringComparer.Ordinal)), "no extra product forwarder owner " + package.Id);
                }
            }
            Require(owners.Count == 15 && owners.All(owner => owner == ProductId + "/lib/" + tfm + "/" + Product), "exact one public product owner across all twenty-one packages " + tfm);
        }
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
        var repo = Absolute(args[1]); var feed = Absolute(args[2]); var version = args[3]; var work = Absolute(args[4]); var manifest = Absolute(args[5]);
        RequireCentralPackageCohort(repo, version);
        Require(version.Length > 0 && version != "0.1.0-preview.0.515" && version != "0.1.0-preview.0.525", "explicit new twenty-one-package version required; old twenty-package profile is retired for this task");
        Require(!Directory.Exists(work) && !File.Exists(work), "fresh external evidence directory required");
        Require(!work.StartsWith(repo.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal), "evidence must be outside repository");
        var files = Directory.GetFiles(feed, "*.nupkg", SearchOption.TopDirectoryOnly); Require(files.Length == 21, "complete feed exactly twenty-one product nupkgs");
        var pins = new List<PackagePin>();
        foreach (var file in files)
        {
            using var zip = ZipFile.OpenRead(file); var info = Identity(zip);
            Require(Ids.Contains(info.Id, StringComparer.Ordinal) && pins.All(row => row.Id != info.Id) && info.Version == version, "exact unique known ID and aligned version: " + info.Id);
            pins.Add(new PackagePin(file, info.Id, info.Version, Hash(file)));
            if (info.Id == ProductId)
            {
                Require(!info.Xml.Descendants().Any(row => row.Name.LocalName == "dependency"), "BCL-only product package has no package dependencies");
                Require(zip.Entries.Where(row => Path.GetFileName(row.FullName) == Product).Select(row => row.FullName).Order().SequenceEqual(Frameworks.Select(tfm => "lib/" + tfm + "/" + Product).Order()), "exact four normal product lib entries");
                foreach (var tfm in Frameworks) CheckProduct(Entry(zip, "lib/" + tfm + "/" + Product), tfm);
            }
        }
        Require(pins.Count == Ids.Length && Ids.All(id => pins.Any(pin => pin.Id == id)), "complete independent twenty-one-ID set");
        PackageOwners(pins.ToArray());
        var producer = Producer(manifest, pins.Single(pin => pin.Id == ProductId));
        Directory.CreateDirectory(work); Save(Path.Combine(work, "producer-proof.json"), producer);
        var sources = new XElement("packageSources", new XElement("clear"), new XElement("add", new XAttribute("key", "actual-rpf"), new XAttribute("value", feed)));
        var mappings = new XElement("packageSourceMapping", new XElement("packageSource", new XAttribute("key", "actual-rpf"), new XElement("package", new XAttribute("pattern", "RPF.*"))));
        if (args.Length == 7)
        {
            var fallback = Absolute(args[6]); Require(Directory.Exists(fallback), "approved fallback directory required");
            sources.Add(new XElement("add", new XAttribute("key", "approved-toolchain"), new XAttribute("value", fallback)));
            mappings.Add(new XElement("packageSource", new XAttribute("key", "approved-toolchain"), new XElement("package", new XAttribute("pattern", "*"))));
        }
        sources.Add(new XElement("add", new XAttribute("key", "nuget.org"), new XAttribute("value", "https://api.nuget.org/v3/index.json")));
        mappings.Add(new XElement("packageSource", new XAttribute("key", "nuget.org"), new XElement("package", new XAttribute("pattern", "*"))));
        var config = Path.Combine(work, "NuGet.Config"); new XDocument(new XElement("configuration", sources, mappings)).Save(config);
        var driver = Proof(typeof(Driver).Assembly.Location, Path.Combine(repo, "validation/ManipulationsPackageTransitionV651/SDK/Driver/Program.cs"));
        var context = new Context(repo, work, feed, version, config, Hash(config), Hash(Path.Combine(work, "producer-proof.json")), Fixture(repo), pins.OrderBy(pin => pin.Id, StringComparer.Ordinal).ToArray(), driver, HashToolSnapshot());
        Save(Path.Combine(work, "context.json"), context);
        Save(Path.Combine(work, "prepare-receipt.json"), new { Status = "PREPARED", ProductAcceptance = "HOLD", RequiredCaseCount = 60, ExactPackageCount = pins.Count, Packages = context.Packages, Driver = driver, ProducerProofSha256 = context.ProducerProofSha256, Scope = "Input/provenance preparation only; no consumer compilation or execution is implied" });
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
        Require(Hash(Path.Combine(c.Work, "producer-proof.json")) == c.ProducerProofSha256, "frozen narrow producer proof changed");
        Same(c.FixturePins, Fixture(c.Repo), "consumer/driver fixture inputs"); Require(Hash(c.Config) == c.ConfigSha256, "config changed");
        Require(Directory.GetFiles(c.Feed, "*.nupkg").Length == 21, "feed count changed");
        foreach (var pin in c.Packages) Require(Hash(pin.Path) == pin.Sha256, "feed input changed " + pin.Id);
        var proof = Proof(c.Driver.Path, Path.Combine(c.Repo, "validation/ManipulationsPackageTransitionV651/SDK/Driver/Program.cs"));
        Require(proof.Sha256 == c.Driver.Sha256 && proof.PdbSha256 == c.Driver.PdbSha256 && proof.Mvid == c.Driver.Mvid, "compiled Driver inputs changed");
    }
    private static string EvaluationName(string mode, string shape, bool cpm) => "evaluate-" + mode + "-" + shape + "-" + (cpm ? "cpm" : "version");
    private static string Case(Context c, string name, string tfm, bool sdk, bool cpm, bool evaluation = false, string shape = "app", string backend = "portable")
    {
        RequireCentralPackageCohort(c.Repo, c.Version);
        Guard(c); var path = Path.Combine(c.Work, name + "-" + tfm); Require(!Directory.Exists(path), "case cannot be reused " + path); Directory.CreateDirectory(path);
        File.Copy(c.Config, Path.Combine(path, "NuGet.Config"));
        File.Copy(Path.Combine(c.Repo, "validation/ManipulationsPackageTransitionV651/SDK/Consumer/Program.cs"), Path.Combine(path, "Program.cs"));
        new XDocument(new XElement("Project", new XElement("PropertyGroup", new XElement("DirectoryPackagesPropsPath", Path.Combine(c.Repo, "Directory.Packages.props"))))).Save(Path.Combine(path, "Directory.Build.props")); File.WriteAllText(Path.Combine(path, "Directory.Build.targets"), "<Project />");
        if (sdk) File.WriteAllText(Path.Combine(path, "global.json"), new JsonObject { ["msbuild-sdks"] = new JsonObject { ["RPF.Sdk"] = c.Version } }.ToJsonString(Json));
        var items = new XElement("ItemGroup");
        // Auto-selection evaluation has no explicit Manipulations reference: this tests the real SDK lists.
        if (!evaluation) items.Add(new XElement(sdk ? "RPFPortablePackageReference" : "PackageReference", new XAttribute("Include", ProductId)));
        if (evaluation)
        {
            items.Add(new XElement("RPFPortablePackageReference", new XAttribute("Include", "RPF.Ribbon")));
            items.Add(new XElement("RPFWindowsPackageReference", new XAttribute("Include", "RPF.Core")));
        }
        var properties = new XElement("PropertyGroup",
            new XElement("OutputType", shape == "library" ? "Library" : "Exe"), new XElement("AssemblyName", "V389.Consumer"), new XElement("TargetFramework", tfm + (backend == "windows" ? "-windows" : "")),
            new XElement("ImplicitUsings", "enable"), new XElement("Nullable", "enable"), new XElement("LangVersion", "latest"), new XElement("DebugType", "portable"),
            new XElement("UseAppHost", "false"), new XElement("Deterministic", "true"), new XElement("EnableNETAnalyzers", "false"), new XElement("TreatWarningsAsErrors", "true"),
            new XElement("RPFVersion", c.Version), new XElement("RPFBackend", backend == "windows" ? "WindowsWpf" : "Portable"), new XElement("EnableWindowsTargeting", "true"),
            new XElement("UseWPF", evaluation ? "true" : "false"), new XElement("RestorePackagesWithLockFile", "true"));
        var project = new XElement("Project", new XAttribute("Sdk", sdk ? "RPF.Sdk/" + c.Version : "Microsoft.NET.Sdk"), properties, items);
        project.Add(new XElement("Target", new XAttribute("Name", "V389Evaluation"),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/evaluation.txt"), new XAttribute("Lines", "Backend=$(RPFEffectiveBackend);RequestedBackend=$(RPFBackend);UseWPF=$(UseWPF);TFM=$(TargetFramework);PortableWpf=$(RPFPortableWpf);OutputType=$(OutputType);CPM=$(ManagePackageVersionsCentrally)"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/packages-evaluated.txt"), new XAttribute("Lines", "@(PackageReference->'%(Identity)|%(Version)|%(VersionOverride)')"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/frameworks-evaluated.txt"), new XAttribute("Lines", "@(FrameworkReference->'%(Identity)')"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/compile-items.txt"), new XAttribute("Lines", "@(Compile->'%(FullPath)')"), new XAttribute("Overwrite", "true")),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/project-references.txt"), new XAttribute("Lines", "@(ProjectReference->'%(FullPath)')"), new XAttribute("Overwrite", "true"))));
        project.Add(new XElement("Target", new XAttribute("Name", "V389CompilerReferences"), new XAttribute("BeforeTargets", "CoreCompile"),
            new XElement("WriteLinesToFile", new XAttribute("File", "$(MSBuildProjectDirectory)/compile-references.txt"), new XAttribute("Lines", "@(ReferencePathWithRefAssemblies->'%(FullPath)|%(NuGetPackageId)|%(NuGetPackageVersion)|%(Aliases)')"), new XAttribute("Overwrite", "true"))));
        new XDocument(project).Save(Path.Combine(path, "Consumer.csproj"));
        Save(Path.Combine(path, "case-inputs.json"), Directory.GetFiles(path).ToDictionary(file => Path.GetFileName(file), Hash)); return path;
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
        Require(Run(c, path, "evaluate", "msbuild", "Consumer.csproj", "-t:V389Evaluation", "-nologo") == 0, "actual project evaluation");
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
        else
        {
            var config = XDocument.Load(c.Config); var allowed = config.Descendants("packageSources").Elements("add").Where(row => (string?)row.Attribute("key") is "approved-toolchain" or "nuget.org").Select(row => (string)row.Attribute("value")!).ToArray();
            Require(allowed.Contains(source!, StringComparer.Ordinal), "approved external dependency origin " + id);
            if (Path.IsPathFullyQualified(source!))
            {
                var filename = Path.GetFileName(file);
                var candidates = new[] { Path.Combine(source!, filename), Path.Combine(source!, id.ToLowerInvariant(), version.ToLowerInvariant(), filename) }.Where(File.Exists).ToArray();
                Require(candidates.Length > 0 && candidates.All(candidate => Hash(candidate) == hashes.Sha256), "actual approved local source archive bytes " + id); sourceArchive = candidates[0];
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
    private static void Graph(Context c, string path, string tfm)
    {
        var assets = JsonNode.Parse(File.ReadAllText(Path.Combine(path, "obj/project.assets.json")))!;
        foreach (var library in assets["libraries"]!.AsObject())
            Require((string?)library.Value?["type"] == "package" && library.Key == ProductId + "/" + c.Version, "only actual BCL-only product package, no project-reference or native/UI graph substitution " + library.Key);
        var target = assets["targets"]![tfm]!.AsObject(); var rows = Assets(target, Product);
        Require(rows.Count == 2 && rows.All(row => row.Library == ProductId + "/" + c.Version && row.Path == "lib/" + tfm + "/" + Product) && rows.Select(row => row.Kind).Order().SequenceEqual(new[] { "compile", "runtime" }), "one exact selected compile/runtime asset");
        Require(!File.ReadAllText(Path.Combine(path, "frameworks-evaluated.txt")).Contains("WindowsDesktop", StringComparison.Ordinal), "no WindowsDesktop framework");
        Require(!File.ReadAllText(Path.Combine(path, "project-references.txt")).Trim().Any(), "no ProjectReference");
    }
    private static void SdkProof(Context c, string path, bool evaluation, params string[] globals)
    {
        var directory = Restored(c, "RPF.Sdk", c.Version); var origin = PackageOrigin(c, "RPF.Sdk", c.Version, null);
        Require(Run(c, path, "preprocess", ["msbuild", "Consumer.csproj", "-nologo", "-preprocess:" + Path.Combine(path, "expanded-project.xml"), .. globals]) == 0, "actual SDK import preprocessing");
        var expanded = File.ReadAllText(Path.Combine(path, "expanded-project.xml"));
        Require(expanded.Contains(Path.Combine(directory, "Sdk", "Sdk.props"), StringComparison.OrdinalIgnoreCase) && expanded.Contains(Path.Combine(directory, "Sdk", "Sdk.targets"), StringComparison.OrdinalIgnoreCase), "actual immutable NuGet RPF.Sdk props/targets imports");
        Require(!File.ReadAllText(Path.Combine(path, "project-references.txt")).Trim().Any(), "SDK did not introduce local ProjectReference");
        Save(Path.Combine(path, "sdk-origin.json"), new { Id = "RPF.Sdk", Version = c.Version, Path = directory, Origin = origin, EvaluationOnly = evaluation, GlobalProperties = globals });
    }
    private static string PackageRow(string id, string version, bool cpm) => id + "||";
    private static void PositiveEvaluation(Context c, string path, string tfm, bool sdk, bool cpm)
    {
        var properties = File.ReadAllLines(Path.Combine(path, "evaluation.txt"));
        Require(properties.Contains("TFM=" + tfm, StringComparer.Ordinal) && properties.Contains("UseWPF=false", StringComparer.Ordinal), "headless exact target and UseWPF=false");
        var packages = File.ReadAllLines(Path.Combine(path, "packages-evaluated.txt"));
        Require(packages.SequenceEqual(new[] { PackageRow(ProductId, c.Version, cpm) }), "only explicit selected product; version resolved by shared central package settings");
        if (sdk) Require(properties.Contains("Backend=Portable", StringComparer.Ordinal), "real packaged SDK portable selection");
        Require(!properties.Contains("PortableWpf=true", StringComparer.Ordinal), "headless project has no WPF bootstrap graph");
        Require(File.ReadAllLines(Path.Combine(path, "compile-items.txt")).SequenceEqual(new[] { Path.Combine(path, "Program.cs") }), "headless consumer source only; no injected SDK bootstrap");
    }
    private static void Output(Context c, string path, string directory, string tfm)
    {
        using var zip = ZipFile.OpenRead(c.Packages.Single(row => row.Id == ProductId).Path); var selected = Entry(zip, "lib/" + tfm + "/" + Product);
        var dll = Path.Combine(directory, Product);
        Require(Directory.GetFiles(directory, Product, SearchOption.AllDirectories).SequenceEqual(new[] { dll }) && Hash(dll) == Hash(selected), "one copied exact selected product DLL");
        CheckProduct(File.ReadAllBytes(dll), tfm); Require(AssemblyName.GetAssemblyName(dll).FullName == ProductIdentity, "physical canonical full identity");
        var refs = File.ReadAllLines(Path.Combine(path, "compile-references.txt")); var productRefs = refs.Where(row => Path.GetFileName(row.Split('|')[0]) == Product).ToArray();
        var expectedReference = Path.Combine(Restored(c, ProductId, c.Version), "lib", tfm, Product);
        Require(productRefs.Length == 1 && productRefs[0].Split('|')[0] == expectedReference && Hash(expectedReference) == Hash(selected) && productRefs[0].Split('|')[1].Equals(ProductId, StringComparison.OrdinalIgnoreCase) && productRefs[0].Split('|')[2] == c.Version, "one actual compiler reference with exact package/path/version/bytes");
        Require(!refs.Any(row => Path.GetFileName(row.Split('|')[0]) is "PresentationCore.dll" or "PresentationFramework.dll" or "System.Xaml.dll" or "RPF.Wpf.Compatibility.dll"), "no UI/Xaml compiler references");
        var depsPath = Path.Combine(directory, "V389.Consumer.deps.json"); var deps = JsonNode.Parse(File.ReadAllText(depsPath))!;
        var target = deps["targets"]![(string)deps["runtimeTarget"]!["name"]!]!.AsObject(); var rows = Assets(target, Product);
        Require(rows.Count == 1 && rows[0] == new Asset(ProductId + "/" + c.Version, "runtime", "lib/" + tfm + "/" + Product) && (string?)deps["libraries"]![rows[0].Library]!["type"] == "package", "actual deps exact package runtime entry");
        Require(target.All(row => row.Key is "V389.Consumer/1.0.0" || row.Key == ProductId + "/" + c.Version), "lean managed runtime deps only");
        var proof = Proof(Path.Combine(directory, "V389.Consumer.dll"), Path.Combine(path, "Program.cs")); Save(Path.Combine(directory, "compiled-source-proof.json"), proof);
        var receiptPath = Path.Combine(directory, "runtime-receipt.json");
        Require(Run(c, path, Path.GetFileName(directory) + "-run", Path.Combine(directory, "V389.Consumer.dll"), Hash(selected), Mvid(selected).ToString(), receiptPath) == 0, "actual public consumer run " + tfm);
        var runtime = JsonNode.Parse(File.ReadAllText(receiptPath))!;
        Require((string?)runtime["Status"] == "PASS" && (string?)runtime["Sha256"] == Hash(selected) && Guid.Parse((string)runtime["Mvid"]!) == Mvid(selected) && (string?)runtime["Location"] == dll && (string?)runtime["Identity"] == ProductIdentity && (string?)runtime["Target"] == ".NETCoreApp,Version=v" + tfm[3..], "runtime exact package path/SHA/MVID/identity/TFM");
        Save(Path.Combine(directory, "output-receipt.json"), new { Status = "PASS", Executed = true, Target = tfm, ProductSha256 = Hash(selected), ProductMvid = Mvid(selected), CompiledSource = proof, DepsSha256 = Hash(depsPath), RuntimeReceiptSha256 = Hash(receiptPath) });
    }
    private static void FreezeEvidence(string path)
    {
        var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories).Where(file => !file.EndsWith("/evidence-pins.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToDictionary(file => Path.GetRelativePath(path, file), Hash, StringComparer.Ordinal);
        Save(Path.Combine(path, "evidence-pins.json"), files);
    }
    private static void CheckEvidence(string path)
    {
        var prior = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(path, "evidence-pins.json")))!;
        var actual = Directory.GetFiles(path, "*", SearchOption.AllDirectories).Where(file => !file.EndsWith("/evidence-pins.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToDictionary(file => Path.GetRelativePath(path, file), Hash, StringComparer.Ordinal);
        Same(prior, actual, "completed case evidence");
    }
    private static void Positive(Context c, string[] frameworks, string[] modes)
    {
        foreach (var tfm in frameworks) foreach (var mode in modes)
        {
            var sdk = mode != "direct"; var cpm = mode == "sdk-cpm"; var path = Case(c, mode, tfm, sdk, cpm);
            Restore(c, path); PositiveEvaluation(c, path, tfm, sdk, cpm); if (sdk) SdkProof(c, path, false);
            Graph(c, path, tfm); FreezeResolved(c, path, sdk); CheckCase(path);
            Require(Run(c, path, "build", "build", "Consumer.csproj", "--no-restore", "-c", "Release", "-m:1", "-p:UseSharedCompilation=false", "--disable-build-servers", "-bl:build.binlog") == 0, "actual consumer compile");
            Output(c, path, Path.Combine(path, "bin/Release", tfm), tfm);
            Require(Run(c, path, "publish", "publish", "Consumer.csproj", "--no-restore", "--no-build", "-c", "Release", "-o", Path.Combine(path, "publish"), "-bl:publish.binlog") == 0, "actual consumer publish");
            Output(c, path, Path.Combine(path, "publish"), tfm); CheckCase(path); Guard(c);
            Save(Path.Combine(path, "receipt.json"), new { Status = "PASS", Target = tfm, Mode = mode, Compiled = true, Executed = true, PublishedExecuted = true, ProductAcceptance = "HOLD", Scope = "Actual lean BCL-only package consumer; separate 17,088-case genuine behavior evidence and whole SDK/native/signing/release gates are outside this proof." }); FreezeEvidence(path);
        }
    }
    private static void Evaluation(Context c, string path, string tfm, string mode, string shape, bool cpm)
    {
        var windows = mode == "windows"; var properties = File.ReadAllLines(Path.Combine(path, "evaluation.txt"));
        Require(properties.Contains("TFM=" + tfm + (windows ? "-windows" : ""), StringComparer.Ordinal), "actual SDK TFM including global normalization");
        Require(properties.Contains("Backend=" + (windows ? "WindowsWpf" : "Portable"), StringComparer.Ordinal), "actual SDK backend");
        Require(properties.Contains("OutputType=" + (shape == "app" ? "Exe" : "Library"), StringComparer.Ordinal) && properties.Contains("CPM=true", StringComparer.Ordinal), "actual app/library shape and shared central package settings");
        var rows = File.ReadAllLines(Path.Combine(path, "packages-evaluated.txt"));
        Require(!rows.Any(row => row.StartsWith(ProductId + "|", StringComparison.Ordinal) && row != PackageRow(ProductId, c.Version, cpm)), "no unexpected product metadata");
        var always = new[] { "RPF.PresentationFramework", "RPF.Reactive", "RPF.System.Xaml", ProductId, "RPF.WindowsBase.Facade" };
        var appOnly = new[] { "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Wpf.Compatibility", "RPF.Baml", "RPF.Browser.Servo" };
        string[] expected = windows ? ["RPF.Core", "RPF.Reactive"] : shape == "app" ? ["RPF.Ribbon", .. always, .. appOnly] : ["RPF.Ribbon", .. always];
        Require(rows.Order(StringComparer.Ordinal).SequenceEqual(expected.Select(id => PackageRow(id, c.Version, cpm)).Order(StringComparer.Ordinal)), "exact SDK portable lists/autoselection or WindowsWpf absence; Version metadata preserved");
        var compile = File.ReadAllLines(Path.Combine(path, "compile-items.txt"));
        var bootstrap = compile.Where(row => Path.GetFileName(row) == "WpfBootstrap.cs").ToArray();
        Require(bootstrap.Length == (!windows && shape == "app" ? 1 : 0), "bootstrap only in portable WPF app; evaluation does not compile it");
        if (!windows)
        {
            Require(properties.Contains("PortableWpf=true", StringComparer.Ordinal), "portable WPF marked");
            Require(!File.ReadAllText(Path.Combine(path, "frameworks-evaluated.txt")).Contains("WindowsDesktop", StringComparison.Ordinal), "portable graph excludes WindowsDesktop");
        }
        else Require(!properties.Contains("PortableWpf=true", StringComparer.Ordinal) && !rows.Any(row => row.StartsWith(ProductId + "|", StringComparison.Ordinal)), "native backend has no portable product");
    }
    private static void Evaluate(Context c, string[] frameworks, string[] modes)
    {
        foreach (var tfm in frameworks) foreach (var mode in modes) foreach (var shape in new[] { "app", "library" }) foreach (var cpm in new[] { false, true })
        {
            var name = EvaluationName(mode, shape, cpm); var path = Case(c, name, tfm, true, cpm, true, shape, mode);
            string[] globals = mode == "globals" ? ["-p:TargetFramework=" + tfm + "-windows", "-p:UseWPF=true", "-p:RPFBackend=Portable"] : [];
            Require(Run(c, path, "evaluate", ["msbuild", "Consumer.csproj", "-t:V389Evaluation", "-nologo", .. globals]) == 0, "actual SDK evaluation only");
            Evaluation(c, path, tfm, mode, shape, cpm); SdkProof(c, path, true, globals); FreezeResolved(c, path, true); CheckCase(path); Guard(c);
            Save(Path.Combine(path, "receipt.json"), new { Status = "EVALUATED_ONLY", Target = tfm, Mode = mode, Shape = shape, CentralPackageManagement = true, LegacyCentralPackageManagementCase = cpm, Compiled = false, Executed = false, ProductAcceptance = "HOLD", Scope = "Actual packaged SDK app/library selection and metadata only. Bootstrap compilation, Windows WPF compilation/design-time/runtime and whole SDK integration remain uncompiled and unexecuted." }); FreezeEvidence(path);
        }
    }
    private static string[] RequiredCases() => Frameworks.SelectMany(tfm => PositiveModes.Select(mode => mode + "-" + tfm).Concat(EvaluationModes.SelectMany(mode => new[] { "app", "library" }.SelectMany(shape => new[] { false, true }.Select(cpm => EvaluationName(mode, shape, cpm) + "-" + tfm))))).ToArray();
    private static void Post(Context c)
    {
        var required = RequiredCases(); Require(required.Length == 60 && required.Distinct().Count() == 60, "independent sixty-case matrix");
        var actual = Directory.GetFiles(c.Work, "receipt.json", SearchOption.AllDirectories);
        Require(actual.All(path => required.Contains(Path.GetFileName(Path.GetDirectoryName(path)!), StringComparer.Ordinal) && Path.GetDirectoryName(Path.GetDirectoryName(path)) == c.Work), "no extra or nested uncounted case receipts");
        var missing = required.Where(name => !File.Exists(Path.Combine(c.Work, name, "receipt.json"))).ToArray();
        foreach (var file in actual)
        {
            var path = Path.GetDirectoryName(file)!; CheckCase(path); CheckEvidence(path);
            var receipt = JsonNode.Parse(File.ReadAllText(file))!; var eval = Path.GetFileName(path).StartsWith("evaluate-", StringComparison.Ordinal);
            Require((string?)receipt["Status"] == (eval ? "EVALUATED_ONLY" : "PASS") && (bool?)receipt["Compiled"] == !eval && (bool?)receipt["Executed"] == !eval, "complete actual receipt scope");
            if (!eval)
            {
                Require((bool?)receipt["PublishedExecuted"] == true, "published execution required");
                foreach (var proofPath in Directory.GetFiles(path, "compiled-source-proof.json", SearchOption.AllDirectories))
                {
                    var prior = JsonSerializer.Deserialize<Artifact>(File.ReadAllText(proofPath))!; var current = Proof(prior.Path, Path.Combine(path, "Program.cs"));
                    Require(current.Sha256 == prior.Sha256 && current.PdbSha256 == prior.PdbSha256 && current.Mvid == prior.Mvid, "compiled DLL/PDB/source proof remains exact");
                }
                Require(Directory.GetFiles(path, "output-receipt.json", SearchOption.AllDirectories).Length == 2, "both build and publish output evidence required");
            }
        }
        Guard(c);
        Save(Path.Combine(c.Work, "post-inputs.json"), new { Status = "IMMUTABLE_INPUTS_PASS", MatrixStatus = missing.Length == 0 ? "COMPLETE_60_CASE_PROFILE" : "HOLD_MISSING_CASES", RequiredCaseCount = required.Length, CompletedCaseCount = required.Length - missing.Length, RequiredCases = required, MissingCases = missing, ExactProductPackageCount = c.Packages.Length, ProductAcceptance = "HOLD", c.Packages, c.ProducerProofSha256, FixturePins = Fixture(c.Repo), Results = actual.Select(path => new { Path = path, Sha256 = Hash(path), Receipt = JsonNode.Parse(File.ReadAllText(path)) }).ToArray(), Scope = "Twelve compiled/run/published/run package cases and forty-eight SDK evaluation-only cases. Narrow producer proof only; no whole-product source-to-pack, native Windows, whole SDK suite, signing or release claim." });
        Require(missing.Length == 0, "incomplete matrix: post-inputs.json retained with HOLD_MISSING_CASES");
    }
}
