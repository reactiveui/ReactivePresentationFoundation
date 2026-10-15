using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length < 3) throw new ArgumentException("Supply portable-only package, dual package, then Windows consumer project.assets.json paths.");
using var original = ZipFile.OpenRead(args[0]);
using var dual = ZipFile.OpenRead(args[1]);
Require(original.GetEntry("lib/net10.0/RPF.Reactive.dll") is not null, "Original portable asset missing.");
Require(!original.Entries.Any(entry => entry.FullName.StartsWith("lib/net10.0-windows", StringComparison.Ordinal)), "Original negative is not portable-only.");
Require(dual.GetEntry("lib/net10.0-windows7.0/RPF.Reactive.dll") is not null, "Dual Windows asset missing.");
Require(Hash(original.GetEntry("lib/net10.0/RPF.Reactive.dll")!) == Hash(dual.GetEntry("lib/net10.0/RPF.Reactive.dll")!), "Portable asset changed during Windows package augmentation.");
using (var stream = dual.GetEntry("RPF.Reactive.nuspec")!.Open())
{
    var document = XDocument.Load(stream);
    var ns = document.Root!.Name.Namespace;
    var metadata = document.Root.Element(ns + "metadata")!;
    var group = metadata.Element(ns + "dependencies")!.Elements(ns + "group").Single(element => (string?)element.Attribute("targetFramework") == "net10.0-windows7.0");
    Require(group.Elements(ns + "dependency").All(element => !((string?)element.Attribute("id"))!.StartsWith("RPF.", StringComparison.Ordinal)), "Windows dependency group imports portable RPF runtime packages.");
}
using (var bytes = new MemoryStream())
{
    using (var stream = dual.GetEntry("lib/net10.0-windows7.0/RPF.Reactive.dll")!.Open()) stream.CopyTo(bytes);
    bytes.Position = 0;
    using var pe = new PEReader(bytes);
    var reader = pe.GetMetadataReader();
    var names = reader.AssemblyReferences.Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name)).ToArray();
    Require(names.Contains("PresentationFramework", StringComparer.Ordinal) && !names.Contains("RPF.WindowsBase", StringComparer.Ordinal), "Actual Windows Reactive assembly has the wrong public WPF reference identity.");
}
var reports = new List<object>();
foreach (var assetPath in args.Skip(2))
{
    using var document = JsonDocument.Parse(File.ReadAllBytes(assetPath));
    foreach (var target in document.RootElement.GetProperty("targets").EnumerateObject())
    {
        if (!target.Name.StartsWith("net10.0-windows", StringComparison.Ordinal)) continue;
        var packages = target.Value.EnumerateObject().ToArray();
        Require(packages.All(package => !package.Name.StartsWith("RPF.WindowsBase/", StringComparison.Ordinal) && !package.Name.StartsWith("RPF.PresentationFramework/", StringComparison.Ordinal) && !package.Name.StartsWith("RPF.PresentationCore/", StringComparison.Ordinal)), "Native consumer selected portable WPF runtime packages.");
        var reactive = packages.Single(package => package.Name.StartsWith("RPF.Reactive/", StringComparison.Ordinal));
        var compile = reactive.Value.GetProperty("compile").EnumerateObject().Select(property => property.Name).ToArray();
        Require(compile.Contains("lib/net10.0-windows7.0/RPF.Reactive.dll", StringComparer.Ordinal), "Native consumer did not select the actual Windows Reactive asset.");
        reports.Add(new { assetPath, target = target.Name, selectedReactive = compile, portableWpfPackages = 0 });
    }
}
Require(reports.Count >= args.Length - 2, "A supplied consumer has no Windows compile target.");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, originalPortableAssetPreserved = true, nativeAssemblyReferenceIdentity = true, consumers = reports, scope = "Actual NuGet package/PE metadata and resolved compile graphs; no WPF runtime execution." }));

static string Hash(ZipArchiveEntry entry)
{
    using var stream = entry.Open();
    return Convert.ToHexString(SHA256.HashData(stream));
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
