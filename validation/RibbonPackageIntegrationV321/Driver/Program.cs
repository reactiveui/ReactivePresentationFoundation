using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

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
InputsGuard.Require(!Directory.Exists(output), "Evidence directory must be fresh.");
InputsGuard.Require(!output.StartsWith(feed + Path.DirectorySeparatorChar, StringComparison.Ordinal) && output != feed, "Evidence must be outside the actual feed.");
Directory.CreateDirectory(output);
var fixture = Path.Combine(output, "pristine");
var packages = Path.Combine(fixture, "artifacts", "packages");
Directory.CreateDirectory(packages);
var all = Directory.GetFiles(feed, "*.nupkg").Order(StringComparer.Ordinal).ToArray();
InputsGuard.Require(all.Length == 20, "Actual complete twenty-package feed required.");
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
    File.Copy(file, Path.Combine(packages, Path.GetFileName(file)));
}
InputsGuard.Require(identities.SetEquals(InputsGuard.Ids), "Actual feed identities differ from independent twenty-ID contract.");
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
var sourceRoot = Path.Combine(repository, "validation/RibbonPackageIntegrationV321");
var files = Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories)
    .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
    .Concat(Directory.GetFiles(fixture, "*", SearchOption.AllDirectories))
    .Concat(Directory.GetFiles(feed, "*", SearchOption.AllDirectories)).Concat(support.Select(relative => Path.Combine(repository, relative)))
    .Concat(new[] { "tools/Build.cs", "tools/InspectPackages.cs", "tools/Release.cs", "tests/RPF.Sdk.Tests/ReleaseTests.cs", "global.json", "Directory.Packages.props" }.Select(relative => Path.Combine(repository, relative)))
    .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(path => path, InputsGuard.Hash, StringComparer.Ordinal);
var frozen = new FrozenInputs(repository, feed, fixture, version!, actors, files);
InputsGuard.OutsideCollection(frozen);
InputsGuard.Save(Path.Combine(output, "inputs.json"), frozen);
Console.WriteLine("Prepared immutable copied twenty-package fixture and paired actual CLI actors; collection is still HOLD.");
