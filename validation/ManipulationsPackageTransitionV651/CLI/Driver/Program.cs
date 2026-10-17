using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

if (args.Length == 2 && args[0] == "pin")
{
    SourceScope.Pin(Path.GetFullPath(args[1]));
    return;
}
if (args.Length == 4 && args[0] == "coverage-proof")
{
    SourceScope.CoverageProof(InputsGuard.Read(Path.GetFullPath(args[1])), Path.GetFullPath(args[2]), Path.GetFullPath(args[3]));
    return;
}
if (args.Length == 2 && args[0] == "post")
{
    var manifest = Path.GetFullPath(args[1]);
    var inputs = InputsGuard.Read(manifest);
    InputsGuard.OutsideCollection(inputs);
    InputsGuard.Save(Path.Combine(Path.GetDirectoryName(manifest)!, "post-inputs.json"), new { verified = true, actors = inputs.Actors, files = inputs.Files });
    return;
}
InputsGuard.Require(args.Length == 6 && args[0] == "prepare", "Usage: prepare repository actual-feed actual-inspect.dll actual-release.dll NEW-evidence-directory | post inputs.json");
var repository = Path.GetFullPath(args[1]);
var feed = Path.GetFullPath(args[2]);
var output = Path.GetFullPath(args[5]);
SourceScope.ValidatePinned(repository);
InputsGuard.Require(!Directory.Exists(output), "Evidence directory must be fresh.");
InputsGuard.Require(!output.StartsWith(feed + Path.DirectorySeparatorChar, StringComparison.Ordinal) && output != feed, "Evidence must be outside the actual feed.");
Directory.CreateDirectory(output);
var fixture = Path.Combine(output, "pristine");
var packages = Path.Combine(fixture, "artifacts", "packages");
Directory.CreateDirectory(packages);
var all = Directory.GetFiles(feed, "*.nupkg").Order(StringComparer.Ordinal).ToArray();
InputsGuard.Require(all.Length == 21, "Actual complete twenty-one-package feed required.");
var identities = new HashSet<string>(StringComparer.Ordinal);
string? version = null;
foreach (var file in all)
{
    using var zip = ZipFile.OpenRead(file);
    var nuspec = zip.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
    using var stream = nuspec.Open();
    var xml = XDocument.Load(stream);
    var metadata = xml.Root!.Elements().Single(element => element.Name.LocalName == "metadata");
    var id = metadata.Elements().Single(element => element.Name.LocalName == "id").Value;
    var actualVersion = metadata.Elements().Single(element => element.Name.LocalName == "version").Value;
    version ??= actualVersion;
    InputsGuard.Require(actualVersion == version && identities.Add(id), "Actual feed must have distinct aligned identities.");
    if (id == "RPF.Ribbon")
    {
        foreach (var tfm in InputsGuard.Frameworks)
        {
            var entry = zip.GetEntry($"lib/{tfm}/System.Windows.Controls.Ribbon.dll") ?? throw new InvalidDataException("Actual Ribbon framework missing.");
            using var input = entry.Open();
            using var copy = new MemoryStream();
            input.CopyTo(copy); copy.Position = 0;
            using var pe = new PEReader(copy);
            var reader = pe.GetMetadataReader();
            var assembly = reader.GetAssemblyDefinition();
            InputsGuard.Require(reader.GetString(assembly.Name) == "System.Windows.Controls.Ribbon" && assembly.Version == new Version(10, 0, 0, 0) && reader.GetString(assembly.Culture) == "" && Convert.ToHexString(reader.GetBlobBytes(assembly.PublicKey)) == "00000000000000000400000000000000", "Actual Ribbon canonical identity differs: " + tfm);
            InputsGuard.Require(reader.TypeDefinitions.Count > 1, "Actual Ribbon cannot be an empty validation PE.");
        }
    }
    if (id == "RPF.Input.Manipulations")
    {
        var dlls = zip.Entries.Where(entry => entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
        InputsGuard.Require(dlls.Length == 4 && dlls.Select(entry => entry.FullName).ToHashSet(StringComparer.Ordinal).SetEquals(InputsGuard.Frameworks.Select(tfm => $"lib/{tfm}/System.Windows.Input.Manipulations.dll")), "Actual Manipulations must have exactly its four canonical DLL entries.");
        foreach (var tfm in InputsGuard.Frameworks)
        {
            var entry = zip.GetEntry($"lib/{tfm}/System.Windows.Input.Manipulations.dll")!;
            using var input = entry.Open();
            using var copy = new MemoryStream(); input.CopyTo(copy); copy.Position = 0;
            using var pe = new PEReader(copy);
            var reader = pe.GetMetadataReader(); var definition = reader.GetAssemblyDefinition();
            InputsGuard.Require(reader.GetString(definition.Name) == "System.Windows.Input.Manipulations" && definition.Version == new Version(10, 0, 0, 0) && reader.GetString(definition.Culture) == "" && Convert.ToHexString(reader.GetBlobBytes(definition.PublicKey)) == "00000000000000000400000000000000" && (definition.Flags & System.Reflection.AssemblyFlags.PublicKey) != 0, "Actual Manipulations canonical identity differs: " + tfm);
            InputsGuard.Require(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type => reader.GetString(type.Name) == "Manipulator2D" && reader.GetString(type.Namespace) == "System.Windows.Input.Manipulations"), "Actual Manipulator2D definition required; metadata-only negative PE forbidden in the positive feed.");
            var packed = copy.ToArray();
            var product = Path.Combine(repository, $"src/RPF.Input.Manipulations/bin/Release/{tfm}/System.Windows.Input.Manipulations.dll");
            InputsGuard.Require(File.Exists(product) && packed.AsSpan().SequenceEqual(File.ReadAllBytes(product)), "Packed positive Manipulations DLL must equal the root-built Release product: " + tfm);
        }
    }
    if (id == "RPF.System.Xaml")
    {
        foreach (var tfm in InputsGuard.Frameworks)
        {
            var entry = zip.GetEntry($"lib/{tfm}/System.Windows.Extensions.dll") ?? throw new InvalidDataException("Unchanged genuine Extensions missing.");
            using var input = entry.Open(); using var copy = new MemoryStream(); input.CopyTo(copy);
            var expectedHash = tfm switch { "net8.0" => "234216D125B119D4B83C8FEDF76B9B766C74FC4F185BEEB0A7DE1D49DC54ACCE", "net9.0" => "17AFA41D3FDE99F68302FCA083D26F37C072892A93F885A5165C912A27C5DCCE", _ => "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9" };
            InputsGuard.Require(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(copy.ToArray())) == expectedHash, "Unchanged genuine Extensions payload policy differs: " + tfm);
        }
    }
    File.Copy(file, Path.Combine(packages, Path.GetFileName(file)));
}
InputsGuard.Require(identities.SetEquals(InputsGuard.Ids), "Actual feed identities differ from independent twenty-one-ID contract.");
var support = new[] { "LICENSE", "assets/branding/rpf-icon.png" }.Concat(InputsGuard.Ids.Select(id => $"src/{id}/README.md"));
foreach (var relative in support)
{
    var destination = Path.Combine(fixture, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(Path.Combine(repository, relative), destination);
}
var actors = new[] { (args[3], "tools/InspectPackages.cs"), (args[4], "tools/Release.cs") }.Select(row =>
{
    var path = Path.GetFullPath(row.Item1);
    var pdb = Path.ChangeExtension(path, ".pdb");
    return new Actor(path, pdb, row.Item2, InputsGuard.Hash(path), InputsGuard.Hash(pdb), InputsGuard.Mvid(path));
}).ToArray();
InputsGuard.Require(actors[0].Path != actors[1].Path && Path.GetFileName(actors[0].Path) == "InspectPackages.dll" && Path.GetFileName(actors[1].Path) == "Release.dll", "Separately compiled actual InspectPackages and Release actor DLLs required.");
var sourceRoot = Path.Combine(repository, "validation/ManipulationsPackageTransitionV651/CLI");
var files = Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories)
    .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
    .Concat(Directory.GetFiles(fixture, "*", SearchOption.AllDirectories))
    .Concat(Directory.GetFiles(feed, "*", SearchOption.AllDirectories)).Concat(support.Select(relative => Path.Combine(repository, relative)))
    .Concat(new[] { "tools/Build.cs", "tools/InspectPackages.cs", "tools/Release.cs", "tests/RPF.Sdk.Tests/ReleaseTests.cs", "global.json", "Directory.Packages.props" }.Select(relative => Path.Combine(repository, relative)))
    .Concat(new[] { "RPF.slnx", "src/RPF.Sdk/Sdk/Sdk.targets" }.Select(relative => Path.Combine(repository, relative)))
    .Concat(Directory.GetFiles(Path.Combine(repository, "src/RPF.Input.Manipulations"), "*", SearchOption.AllDirectories).Where(path => !path.Contains("/obj/", StringComparison.Ordinal) && (!path.Contains("/bin/", StringComparison.Ordinal) || InputsGuard.Frameworks.Any(tfm => path.EndsWith($"/bin/Release/{tfm}/System.Windows.Input.Manipulations.dll", StringComparison.Ordinal)))))
    .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(path => path, InputsGuard.Hash, StringComparer.Ordinal);
var frozen = new FrozenInputs(repository, feed, fixture, version!, actors, files);
InputsGuard.OutsideCollection(frozen);
InputsGuard.Save(Path.Combine(output, "inputs.json"), frozen);
Console.WriteLine("Prepared immutable copied twenty-one-package fixture and paired actual CLI actors; collection is still HOLD.");
