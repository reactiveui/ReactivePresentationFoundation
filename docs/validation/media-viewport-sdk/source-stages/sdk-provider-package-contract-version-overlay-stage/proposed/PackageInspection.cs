using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

using static Contract;
internal static class PackageInspection
{
internal static object Inspect(string source, string compiler, string packages, string? native)
{
    var seen = new HashSet<string>(StringComparer.Ordinal);
    var inspected = new List<object>();
    var files = Directory.GetFiles(packages, "*.nupkg");
    Require(files.Length == ids.Length, $"Expected exactly17 actual packages; found {files.Length}");
    foreach (var file in files.Order(StringComparer.Ordinal))
    {
        using var zip = ZipFile.OpenRead(file);
        Require(zip.Entries.Select(e => e.FullName).Distinct(StringComparer.Ordinal).Count() == zip.Entries.Count, "Duplicate ZIP payload paths.");
        var specs = zip.Entries.Where(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).ToArray();
        Require(specs.Length == 1, "Expected exactly one nuspec.");
        using var specStream = specs[0].Open();
        var xml = XDocument.Load(specStream);
        var ns = xml.Root!.Name.Namespace;
        var metadata = xml.Root.Element(ns + "metadata")!;
        var id = metadata.Element(ns + "id")!.Value;
        Require(ids.Contains(id, StringComparer.Ordinal) && seen.Add(id), "Unexpected/duplicate actual package ID.");
        Require(metadata.Element(ns + "version")!.Value == ValidationVersion, "Package version mismatch.");
        Require(metadata.Element(ns + "license")?.Attribute("type")?.Value == "file" && metadata.Element(ns + "license")?.Value == "LICENCE", "License metadata mismatch.");
        foreach (var name in new[] { "LICENCE", "LICENSE" }) Match(zip, name, Path.Combine(source, name));
        Require(metadata.Element(ns + "icon")?.Value == "rpf-icon.png", "Icon declaration differs.");
        Match(zip, "rpf-icon.png", Path.Combine(source, "assets/branding/rpf-icon.png"));
        var managed = new List<object>();
        var lib = zip.Entries.Where(e => e.FullName.StartsWith("lib/", StringComparison.Ordinal) && e.FullName.EndsWith(".dll", StringComparison.Ordinal)).ToArray();
        if (id == "RPF.Sdk") Require(lib.Length == 0, "SDK unexpectedly contains runtime lib payload.");
        else
        {
            Require(lib.Length == 1 && lib[0].FullName.StartsWith("lib/net10.0/", StringComparison.Ordinal), "Scoped runtime package must have exactly one net10.0 assembly.");
            var expected = id switch { "RPF.PresentationCore" => "PresentationCore", "RPF.PresentationFramework" => "PresentationFramework", "RPF.WindowsBase.Facade" => "WindowsBase", "RPF.System.Xaml" => "System.Xaml", _ => id };
            managed.Add(Assembly(lib[0], expected));
            if (expected is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml")
            {
                using var input = lib[0].Open(); using var copy = new MemoryStream(); input.CopyTo(copy); copy.Position = 0;
                using var pe = new PEReader(copy); var md = pe.GetMetadataReader();
                var key = expected == "System.Xaml" ? "microsoft-ecma-public.snk" : "microsoft-wpf-public.snk";
                Require(md.GetBlobBytes(md.GetAssemblyDefinition().PublicKey).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(source, "build/keys", key))), "Fixed WPF CLR public key differs.");
            }
        }
        var nativeEntries = zip.Entries.Where(e => e.FullName.Contains("/native/", StringComparison.Ordinal)).ToArray();
        if (native is not null && id is ("RPF.Native" or "RPF.Platform.Rust"))
        {
            var name = id == "RPF.Native" ? "librpf_native.so" : "librpf_window.so";
            Require(nativeEntries.Length == 1, "Expected exactly one actual core Linux-x64 native entry.");
            Match(zip, $"runtimes/linux-x64/native/{name}", Path.Combine(native!, "linux-x64", name));
        }
        else Require(nativeEntries.Length == 0, "Unexpected native payload in scoped package.");
        if (id == "RPF.Sdk")
        {
            foreach (var name in new[] { "Sdk.targets", "DesktopNativeAssets.targets", "WpfBootstrap.cs", "rpf-icon.ico" }) Match(zip, "Sdk/" + name, Path.Combine(source, "src/RPF.Sdk/Sdk", name));
            Require(HashEntry(zip.GetEntry("Sdk/WpfBootstrap.cs")!) == BootstrapHash, "SDK bootstrap is not final reviewed source.");
            using var props = zip.GetEntry("Sdk/Sdk.props")!.Open();
            var propsDoc = XDocument.Load(props);
            Require(propsDoc.Descendants("RPFVersion").Any(e => e.Value == ValidationVersion), "SDK runtime version not baked to package version.");
            foreach (var actual in Directory.GetFiles(compiler, "*", SearchOption.AllDirectories)) Match(zip, "tools/net10.0/" + Path.GetRelativePath(compiler, actual).Replace('\\', '/'), actual);
            foreach (var required in new[] { "RPF.Xaml.Compiler.dll", "RPF.Xaml.Compiler.runtimeconfig.json", "RPF.Xaml.Compiler.deps.json" }) Require(zip.GetEntry("tools/net10.0/" + required) is not null, "Missing actual compiler publication.");
            managed.Add(Assembly(zip.GetEntry("tools/net10.0/RPF.Xaml.Compiler.dll")!, "RPF.Xaml.Compiler"));
        }
        var dependencies = metadata.Descendants(ns + "dependency").Select(e => new { id = e.Attribute("id")?.Value, version = e.Attribute("version")?.Value, exclude = e.Attribute("exclude")?.Value }).ToArray();
        foreach (var dep in dependencies.Where(d => d.id is not null && ids.Contains(d.id, StringComparer.Ordinal))) Require(dep.version == ValidationVersion || dep.version == $"[{ValidationVersion}, )" || dep.version == $"[{ValidationVersion}]", $"First-party dependency {dep.id} has incompatible validation version {dep.version}");
        var inventory = zip.Entries.Where(e => !e.FullName.EndsWith('/')).Select(e => new { path = e.FullName, bytes = e.Length, sha256 = HashEntry(e) }).ToArray();
        inspected.Add(new { id, version = ValidationVersion, file = Guard(file), dependencies, managed, nativePayloadCount = nativeEntries.Length, inventory });
    }
    return inspected;
}
}
