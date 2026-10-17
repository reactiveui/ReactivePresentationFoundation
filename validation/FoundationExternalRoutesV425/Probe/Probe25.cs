using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Performance", "CA1851:Possible multiple enumerations", Justification = "The unchanged V325 synthetic control helper intentionally constructs independent definition sets from the supplied enumerable; its source is retained byte-for-byte.", Scope = "member", Target = "~M:RPF.BuildTools.WindowsBaseMigrationGuard.ControlNode(RPF.BuildTools.WindowsBaseMigrationGuard.Identity,System.Collections.Generic.IEnumerable{System.String},System.Collections.Generic.Dictionary{System.String,RPF.BuildTools.WindowsBaseMigrationGuard.Identity})")]

namespace RPF.BuildTools;

public static partial class WindowsBaseMigrationGuard
{
    private const string InventoryHash = "03e5a4d6954b5f503948edb25be1680235c003daf7270ad17353cf44f302a8dc";
    private static readonly string[] RequiredFrameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private sealed record FilePin(string Path, string Sha256);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json creates this private record while deserializing the pinned manifest.")]
    private sealed record ImagePin(string Path, string Sha256, Identity Identity, string PackageId, string PackageVersion, string Entry);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json creates this private record while deserializing the pinned manifest.")]
    private sealed record PackagePin(string Id, string Version, string SourceUrl, FilePin Archive, FilePin Nuspec);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json creates this private record while deserializing the pinned manifest.")]
    private sealed record TargetPins(string Tfm, string PackageAssetTfm, ImagePin ObservedSource, string SourceKind,
        FilePin CompilerInvocation, ImagePin[] Compiler, ImagePin[] Runtime);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json creates this private record while deserializing the pinned manifest.")]
    private sealed record Pins(string Schema, bool MigrationReceipt, FilePin Inventory, ImagePin Canonical,
        FilePin Compiler, PackagePin[] Packages, TargetPins[] Frameworks);
    private sealed record Expected(int Row, string Name, string Kind, int ImplementationRow, Identity Target);
    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256Regex();
    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void WriteNew<T>(string path, T value)
    {
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(output, value, new JsonSerializerOptions { WriteIndented = true });
    }
    private static byte[] ReadPinned(FilePin pin, List<FilePin> inputs)
    {
        if (!System.IO.Path.IsPathFullyQualified(pin.Path) || !Sha256Regex().IsMatch(pin.Sha256))
            throw new InvalidDataException("Invalid absolute path or SHA256 pin.");
        byte[] bytes = File.ReadAllBytes(pin.Path);
        RequireExternalDigest(bytes, pin.Sha256);
        inputs.Add(pin);
        return bytes;
    }
    private static Image Open(ImagePin pin, List<FilePin> inputs)
    {
        var image = new Image(ReadPinned(new(pin.Path, pin.Sha256), inputs));
        if (image.Identity != pin.Identity)
        {
            image.Dispose();
            throw new InvalidDataException("Pinned physical identity mismatch: " + pin.Path);
        }
        return image;
    }
    private static void RequireRawShape(Export expected, Export actual)
    {
        if (actual.Name != expected.Name || actual.Namespace != expected.Namespace || actual.SimpleName != expected.SimpleName ||
            actual.Attributes != expected.Attributes || actual.TypeDefinitionId != expected.TypeDefinitionId ||
            actual.ImplementationKind != expected.ImplementationKind || actual.ParentName != expected.ParentName || actual.Target != expected.Target ||
            actual.ParentRow.HasValue != expected.ParentRow.HasValue || (actual.ParentRow is int parent && actual.ImplementationRow != parent))
            throw new InvalidDataException("Raw canonical export mismatch: " + expected.Name);
        // Numeric handles are image-local. ParentName was derived from the actual raw parent handle;
        // both original ParentRow/ImplementationRow values are retained in the report.
    }
    private static void RequireDirectDefinition(Image image, string name)
    {
        var definitions = image.Definitions().Where(x => x.Name == name).ToArray();
        string? parent = name.Contains('+') ? name[..name.LastIndexOf('+')] : null;
        if (definitions.Length != 1 || definitions[0].Visibility != (parent is null ? 1 : 5) || definitions[0].ParentName != parent)
            throw new InvalidDataException("Wrong direct destination definition/visibility/parent: " + name);
    }

    public static void InspectInputs(string destination, string[] paths)
    {
        List<object> images = [];
        List<FilePin> inputs = [];
        foreach (var path in paths)
        {
            string fullPath = Path.GetFullPath(path);
            byte[] bytes = File.ReadAllBytes(fullPath);
            var pin = new FilePin(fullPath, Digest(bytes));
            inputs.Add(pin);
            using var image = new Image(bytes);
            _ = image.Node();
            images.Add(new { pin.Path, pin.Sha256, image.Identity, image.Mvid,
                Definitions = image.Definitions(), Exports = image.Exports(), AssemblyRefs = image.References() });
        }
        foreach (var pin in inputs) RequireExternalDigest(File.ReadAllBytes(pin.Path), pin.Sha256);
        WriteNew(destination, new { Schema = "rpf.foundation-external-input-observation.v425", MigrationReceipt = false, Images = images });
    }

    public static int Probe25(string manifestPath, string destination)
    {
        List<string> failures = [], dependencyFailures = [];
        List<object> reports = [];
        List<FilePin> inputs = [];
        try
        {
            string absoluteManifest = Path.GetFullPath(manifestPath);
            byte[] manifestBytes = File.ReadAllBytes(absoluteManifest);
            inputs.Add(new(absoluteManifest, Digest(manifestBytes)));
            var pins = JsonSerializer.Deserialize<Pins>(manifestBytes) ?? throw new InvalidDataException("Null manifest.");
            if (pins.Schema != "rpf.foundation-external-route-pins.v425" || pins.MigrationReceipt)
                throw new InvalidDataException("Wrong probe pin schema or MigrationReceipt marker.");
            if (pins.Inventory.Sha256 != InventoryHash) throw new InvalidDataException("Wrong exact V403 inventory pin.");
            string inventory = System.Text.Encoding.UTF8.GetString(ReadPinned(pins.Inventory, inputs));
            var expected = inventory.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line =>
            {
                var columns = line.TrimEnd('\r').Split('\t');
                var identity = columns[4].Split(", ", StringSplitOptions.None);
                return new Expected(int.Parse(columns[0], System.Globalization.CultureInfo.InvariantCulture), columns[1], columns[2], int.Parse(columns[3], System.Globalization.CultureInfo.InvariantCulture),
                    new Identity(identity[0], identity[1][8..], string.Empty, identity[3][15..]));
            }).ToArray();
            if (expected.Length != 25 || expected.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != 25)
                throw new InvalidDataException("Wrong inventory count.");
            _ = ReadPinned(pins.Compiler, inputs);
            if (!pins.Frameworks.Select(x => x.Tfm).Order(StringComparer.Ordinal).SequenceEqual(RequiredFrameworks.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exactly four distinct target frameworks required.");
            var packageVersions = ValidateReviewedPackageProfile(pins.Packages);
            foreach (var package in pins.Packages)
            {
                _ = ReadPinned(package.Archive, inputs);
                _ = ReadPinned(package.Nuspec, inputs);
            }
            if (pins.Packages.Length is 5 or 8) ValidateFivePackageAssets(pins, inputs);
            using var canonical = Open(pins.Canonical, inputs);
            if (canonical.Identity != new Identity(WindowsBase, "10.0.0.0", string.Empty, PresentationPublicKey))
                throw new InvalidDataException("Wrong genuine canonical identity.");
            var canonicalExports = canonical.Exports();
            foreach (var item in expected)
            {
                var rows = canonicalExports.Where(x => x.Name == item.Name).ToArray();
                if (rows.Length != 1 || rows[0].Row != item.Row || rows[0].ImplementationKind != item.Kind ||
                    rows[0].ImplementationRow != item.ImplementationRow || rows[0].Target != item.Target ||
                    rows[0].Attributes != (item.Kind == "ExportedType" ? 0 : 0x00200000))
                    throw new InvalidDataException("Genuine canonical does not match exact V403 inventory: " + item.Name);
            }
            foreach (var target in pins.Frameworks)
            {
                try
                {
                    string assetTfm = target.Tfm == "net11.0" ? "net10.0" : target.Tfm;
                    if (target.PackageAssetTfm != assetTfm) throw new InvalidDataException("Wrong explicit portable package asset TFM.");
                    _ = ReadPinned(target.CompilerInvocation, inputs);
                    using var observed = Open(target.ObservedSource, inputs);
                    if (target.SourceKind == "carrier25")
                    {
                        if (observed.Identity.Name != "RPF.Validation.FoundationExternalCarrierV425" || observed.Exports().Length != 25)
                            throw new InvalidDataException("Carrier must have its noncanonical name and exactly 25 raw exports.");
                    }
                    else if ((target.SourceKind != "candidate-windowsbase" && target.SourceKind != "canonical-oracle") || observed.Identity != canonical.Identity)
                        throw new InvalidDataException("Unknown source kind or wrong candidate WindowsBase identity.");
                    // The entire raw table is read, so nested rows with Attributes=0 cannot disappear in an IsForwarder filter.
                    var observedRows = observed.Exports();
                    var selectedRows = observedRows.Where(x => expected.Any(e => e.Name == x.Name)).ToArray();
                    if (selectedRows.Length != 25 || selectedRows.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != 25)
                        throw new InvalidDataException("Observed source is missing/duplicating one or more of the exact 25 rows.");
                    if (observedRows.Any(x => (x.Target.Name is "System.IO.Packaging" or "System.Security.Permissions" or "System.Windows.Extensions") && !expected.Any(e => e.Name == x.Name)))
                        throw new InvalidDataException("Unexpected Packaging/Permissions/Extensions export outside the exact inventory.");
                    foreach (var item in expected)
                        RequireRawShape(canonicalExports.Single(x => x.Name == item.Name), selectedRows.Single(x => x.Name == item.Name));
                    foreach (var role in new[] { (Name: "compiler", Images: target.Compiler), (Name: "runtime", Images: target.Runtime) })
                    {
                        List<Image> opened = [];
                        try
                        {
                            Dictionary<Identity, ExternalRouteNode> graph = [];
                            var sourceNode = observed.Node() with { Exports = selectedRows.ToDictionary(x => x.Name, x => x.Target, StringComparer.Ordinal) };
                            AddExternalNode(graph, sourceNode);
                            foreach (string required in new[] { "System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions", "System.ObjectModel" })
                                if (role.Images.Count(x => x.Identity.Name == required) != 1)
                                    throw new InvalidDataException("Required external role missing/duplicated: " + role.Name + ":" + required);
                            foreach (var pin in role.Images)
                            {
                                string expectedEntry = pin.Identity.Name == "System.Windows.Extensions"
                                    ? $"runtimes/win/lib/{assetTfm}/System.Windows.Extensions.dll" : $"lib/{assetTfm}/{pin.Identity.Name}.dll";
                                if (packageVersions.TryGetValue(pin.Identity.Name, out var version) &&
                                    (pin.PackageId != pin.Identity.Name || pin.PackageVersion != version || pin.Entry != expectedEntry))
                                    throw new InvalidDataException("Wrong portable implementation entry/role: " + pin.Path);
                                var image = Open(pin, inputs);
                                opened.Add(image);
                                AddExternalNode(graph, image.Node());
                            }
                            ValidateExternalDefinitionOwners(graph);
                            List<object> routes = [];
                            foreach (var item in expected)
                            {
                                List<Identity> hops = [];
                                Identity final = ResolveExternalRoute(graph, observed.Identity, item.Name, hops);
                                if (final != item.Target) throw new InvalidDataException("Wrong exact final owner: " + item.Name);
                                var owner = opened.Single(x => x.Identity == final);
                                RequireDirectDefinition(owner, item.Name);
                                routes.Add(new { item.Name, Hops = hops, DefinitionOwner = final,
                                    Canonical = canonicalExports.Single(x => x.Name == item.Name), Observed = selectedRows.Single(x => x.Name == item.Name),
                                    Definition = owner.Definitions().Single(x => x.Name == item.Name) });
                            }
                            // A distinct, strict result for ALL pinned dependency images, exports and AssemblyRefs.
                            // Net11 compatible net10 assets may expose legitimate higher-version binding; exact graph reports that mismatch.
                            List<object> dependencies = [];
                            foreach (var image in opened)
                            {
                                foreach (var reference in image.References())
                                {
                                    bool exact = graph.ContainsKey(reference);
                                    dependencies.Add(new { Source = image.Identity, Reference = reference, ExactImagePresent = exact });
                                    if (!exact) dependencyFailures.Add($"{target.Tfm}/{role.Name}: missing exact AssemblyRef image {reference} from {image.Identity}.");
                                }
                                foreach (var name in graph[image.Identity].Exports.Keys)
                                {
                                    try { _ = ResolveExternalRoute(graph, image.Identity, name, []); }
                                    catch (InvalidDataException error) { dependencyFailures.Add($"{target.Tfm}/{role.Name}: {error.Message}"); }
                                }
                            }
                            reports.Add(new { Framework = target.Tfm, AssetFramework = assetTfm, Role = role.Name,
                                SourceKind = target.SourceKind, Source = target.ObservedSource, target.CompilerInvocation,
                                SourceMvid = observed.Mvid, Routes25 = routes,
                                Inputs = role.Images.Select((pin, i) => new { Pin = pin, opened[i].Mvid }).ToArray(), Dependencies = dependencies });
                        }
                        finally { foreach (var image in opened) image.Dispose(); }
                    }
                }
                catch (Exception error) when (error is InvalidDataException or BadImageFormatException or IOException or InvalidOperationException or ArgumentException)
                { failures.Add(target.Tfm + ": " + error.Message); }
            }
            // Rehash every input after all metadata walks; an input that changed during the probe cannot pass.
            foreach (var pin in inputs) RequireExternalDigest(File.ReadAllBytes(pin.Path), pin.Sha256);
        }
        catch (Exception error) when (error is InvalidDataException or BadImageFormatException or IOException or JsonException or InvalidOperationException or ArgumentException)
        { failures.Add(error.Message); }
        bool routesPass = failures.Count == 0 && reports.Count == 8;
        bool dependencyPass = dependencyFailures.Count == 0 && routesPass;
        WriteNew(destination, new { Schema = "rpf.foundation-external-route-probe.v425", MigrationReceipt = false,
            Scope = "Exact remaining 25 canonical exports; independent compiler/runtime metadata roles for four TFMs",
            Pass = routesPass && dependencyPass, Routes25Pass = routesPass, ExactDependencyClosurePass = dependencyPass,
            Failures = failures, DependencyFailures = dependencyFailures, Inputs = inputs.Distinct().ToArray(), FrameworkRoles = reports });
        return routesPass && dependencyPass ? 0 : 1;
    }
}
