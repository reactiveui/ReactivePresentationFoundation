using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

// Source-only authoring: root owns all builds, packing and execution.
// run SOURCE FRESH_OUTPUT [CORE_NATIVE_ROOT]; inspect SOURCE OUTPUT [CORE_NATIVE_ROOT]
const string Version = "0.0.0-sdk-validation";
const string BootstrapHash = "b701fa1bdae181efe20c12afd68ec38b3ffbcc6eb0afc23fbb82d19d42949fb7";
var ids = new[] { "RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Sdk" };
if (args.Length is < 3 or > 4 || args[0] is not ("run" or "inspect")) throw new ArgumentException("run|inspect SOURCE OUTPUT [CORE_NATIVE_ROOT]");
var source = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
var native = args.Length == 4 ? Path.GetFullPath(args[3]) : null;
var compiler = Path.Combine(source, "artifacts/compiler");
var packages = Path.Combine(output, "packages");
var receipt = new Dictionary<string, object?> { ["scope"] = "Actual local net10.0 validation-version packages; optional media/viewport engines absent; no publication, signing, full multi-framework or six-RID distribution gate claim.", ["source"] = source, ["version"] = Version, ["startedUtc"] = DateTimeOffset.UtcNow, ["status"] = "Started" };
var steps = new List<object>();
receipt["steps"] = steps;
Dictionary<string, string>? baseline = null;
var outputAllocated = false;
try
{
    if (args[0] == "run")
    {
        Require(!Directory.Exists(output) && !File.Exists(output), "Execution output must be fresh.");
        Require(!Directory.Exists(compiler), "Compiler output must be absent; preserve existing historical output separately before running.");
    }
    Directory.CreateDirectory(output);
    outputAllocated = true;
    foreach (var id in ids) Require(File.Exists(Path.Combine(source, $"src/{id}/{id}.csproj")), $"Missing explicit project {id}");
    Require(HashFile(Path.Combine(source, "src/RPF.Sdk/Sdk/WpfBootstrap.cs")) == BootstrapHash, "Reviewed final bootstrap guard differs.");
    baseline = Snapshot(source);
    receipt["sourceBefore"] = baseline;
    if (native is not null) receipt["coreNativeProvenance"] = ValidateNative(source, native);
    if (args[0] == "run")
    {
        Directory.CreateDirectory(packages);
        await Run("compiler-publish", ["publish", "src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj", "-c", "Release", "-f", "net10.0", "-p:TargetFrameworks=net10.0", $"-p:PackageVersion={Version}", $"-p:Version={Version}", "-o", compiler, "--disable-build-servers"]);
        foreach (var id in ids)
        {
            var argv = new List<string> { "pack", $"src/{id}/{id}.csproj", "-c", "Release", "-p:TargetFrameworks=net10.0", $"-p:PackageVersion={Version}", $"-p:Version={Version}", "-p:RPFOptionalNativeAssetsRoot=", "-p:RPFOptionalNativeNoticesRoot=", "-o", packages, "--disable-build-servers" };
            if (native is not null) argv.Add($"-p:RPFNativeAssetsRoot={native}");
            await Run(id + "-pack", argv.ToArray());
        }
    }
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
        Require(metadata.Element(ns + "version")!.Value == Version, "Package version mismatch.");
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
            Require(propsDoc.Descendants("RPFVersion").Any(e => e.Value == Version), "SDK runtime version not baked to package version.");
            foreach (var actual in Directory.GetFiles(compiler, "*", SearchOption.AllDirectories)) Match(zip, "tools/net10.0/" + Path.GetRelativePath(compiler, actual).Replace('\\', '/'), actual);
            foreach (var required in new[] { "RPF.Xaml.Compiler.dll", "RPF.Xaml.Compiler.runtimeconfig.json", "RPF.Xaml.Compiler.deps.json" }) Require(zip.GetEntry("tools/net10.0/" + required) is not null, "Missing actual compiler publication.");
            managed.Add(Assembly(zip.GetEntry("tools/net10.0/RPF.Xaml.Compiler.dll")!, "RPF.Xaml.Compiler"));
        }
        var dependencies = metadata.Descendants(ns + "dependency").Select(e => new { id = e.Attribute("id")?.Value, version = e.Attribute("version")?.Value, exclude = e.Attribute("exclude")?.Value }).ToArray();
        foreach (var dep in dependencies.Where(d => d.id is not null && ids.Contains(d.id, StringComparer.Ordinal))) Require(dep.version == Version || dep.version == $"[{Version}, )" || dep.version == $"[{Version}]", $"First-party dependency {dep.id} has incompatible validation version {dep.version}");
        var inventory = zip.Entries.Where(e => !e.FullName.EndsWith('/')).Select(e => new { path = e.FullName, bytes = e.Length, sha256 = HashEntry(e) }).ToArray();
        inspected.Add(new { id, version = Version, file = Guard(file), dependencies, managed, nativePayloadCount = nativeEntries.Length, inventory });
    }
    receipt["packages"] = inspected;
    receipt["status"] = "All17ScopedLocalPackageContractsPassed";
}
catch (Exception error)
{
    receipt["status"] = "StoppedOnFailure";
    receipt["failure"] = error.ToString();
    Environment.ExitCode = 1;
}
finally
{
    if (baseline is not null)
    {
        var after = Snapshot(source);
        receipt["sourceAfter"] = after;
        var same = baseline.Count == after.Count && baseline.All(p => after.TryGetValue(p.Key, out var hash) && hash == p.Value);
        receipt["sourcesUnchanged"] = same;
        if (!same) { receipt["status"] = "StoppedOnSourceChange"; Environment.ExitCode = 1; }
    }
    receipt["finishedUtc"] = DateTimeOffset.UtcNow;
    if (outputAllocated) File.WriteAllText(Path.Combine(output, args[0] == "run" ? "receipt.json" : "inspection-receipt.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
}
Console.WriteLine(receipt["status"]);

async Task Run(string id, string[] argv)
{
    var stdout = Path.Combine(output, id + ".stdout.log");
    var stderr = Path.Combine(output, id + ".stderr.log");
    var info = new ProcessStartInfo("dotnet") { WorkingDirectory = source, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    foreach (var arg in argv) info.ArgumentList.Add(arg);
    using var process = Process.Start(info) ?? throw new InvalidOperationException("Child process did not start.");
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(10));
    using var outFile = File.Create(stdout);
    using var errFile = File.Create(stderr);
    var copyOut = process.StandardOutput.BaseStream.CopyToAsync(outFile);
    var copyErr = process.StandardError.BaseStream.CopyToAsync(errFile);
    var timedOut = false;
    try { await process.WaitForExitAsync(deadline.Token); }
    catch (OperationCanceledException) { timedOut = true; process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
    await Task.WhenAll(copyOut, copyErr);
    outFile.Close(); errFile.Close();
    steps.Add(new { id, executable = "dotnet", argv, directory = source, exitCode = process.ExitCode, timedOut, stdout = Guard(stdout), stderr = Guard(stderr) });
    File.WriteAllText(Path.Combine(output, "receipt.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
    Require(!timedOut && process.ExitCode == 0, "Actual process failed: " + id);
    Require(baseline!.All(p => HashFile(p.Key) == p.Value), "Guarded source changed during process.");
}
static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
static string HashFile(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
static object Guard(string path) => new { path = Path.GetFullPath(path), bytes = new FileInfo(path).Length, sha256 = HashFile(path) };
static string HashEntry(ZipArchiveEntry entry) { using var stream = entry.Open(); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
static void Match(ZipArchive zip, string name, string path) { Require(zip.GetEntry(name) is { } entry && HashEntry(entry) == HashFile(path), "Missing or differing package payload " + name); }
static object Assembly(ZipArchiveEntry entry, string expected)
{
    using var input = entry.Open(); using var copy = new MemoryStream(); input.CopyTo(copy); copy.Position = 0;
    using var pe = new PEReader(copy);
    Require(pe.HasMetadata && pe.PEHeaders.CorHeader is not null, "Payload lacks actual CLR metadata.");
    var metadata = pe.GetMetadataReader(); var definition = metadata.GetAssemblyDefinition(); var name = metadata.GetString(definition.Name);
    Require(name == expected, "CLR assembly identity differs: " + name);
    if (expected is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml") Require(definition.Version == new System.Version(10, 0, 0, 0), "WPF fixed assembly version differs.");
    return new { path = entry.FullName, name, version = definition.Version.ToString(), publicKey = Convert.ToHexStringLower(metadata.GetBlobBytes(definition.PublicKey)), sha256 = HashEntry(entry) };
}
static Dictionary<string, string> Snapshot(string root)
{
    var paths = new List<string>();
    foreach (var area in new[] { "src", "build", "scripts", "native", "assets/branding" }) paths.AddRange(Directory.GetFiles(Path.Combine(root, area), "*", SearchOption.AllDirectories).Where(p => !Path.GetRelativePath(root, p).Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj" or "target")));
    paths.AddRange(Directory.GetFiles(root, "*").Where(p => Path.GetFileName(p) is not "README.md"));
    return paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, HashFile, StringComparer.Ordinal);
}
static object ValidateNative(string source, string native)
{
    var paths = new List<string>();
    foreach (var crate in new[] { "rpf-native", "rpf-window" })
    {
        foreach (var name in new[] { "Cargo.toml", "Cargo.lock" }) paths.Add($"native/{crate}/{name}");
        if (File.Exists(Path.Combine(source, $"native/{crate}/build.rs"))) paths.Add($"native/{crate}/build.rs");
        paths.AddRange(Directory.GetFiles(Path.Combine(source, $"native/{crate}/src"), "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(source, p).Replace('\\', '/')));
    }
    using var fingerprint = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    void Field(byte[] data) { var count = new byte[8]; System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(count, data.Length); fingerprint.AppendData(count); fingerprint.AppendData(data); }
    Field(Encoding.UTF8.GetBytes("RPF native source fingerprint v1"));
    foreach (var path in paths.Order(StringComparer.Ordinal)) { Field(Encoding.UTF8.GetBytes(path)); Field(Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(source, path)).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n'))); }
    var sourceHash = Convert.ToHexStringLower(fingerprint.GetHashAndReset());
    var manifestPath = Path.Combine(native, "linux-x64/native-manifest.json");
    using var document = JsonDocument.Parse(File.ReadAllText(manifestPath)); var root = document.RootElement;
    Require(root.GetProperty("schemaVersion").GetInt32() == 1 && root.GetProperty("rid").GetString() == "linux-x64", "Native manifest schema/RID differs.");
    Require(string.Equals(root.GetProperty("sourceSha256").GetString(), sourceHash, StringComparison.OrdinalIgnoreCase), "Core native manifest does not match current source.");
    var files = root.GetProperty("files").EnumerateArray().ToArray();
    Require(files.Length == 2, "Expected exactly two core native files.");
    foreach (var name in new[] { "librpf_native.so", "librpf_window.so" })
    {
        var entry = files.Single(e => e.GetProperty("name").GetString() == name); var path = Path.Combine(native, "linux-x64", name);
        Require(string.Equals(entry.GetProperty("sha256").GetString(), HashFile(path), StringComparison.OrdinalIgnoreCase), "Actual core native digest differs.");
        var header = new byte[20]; using var binary = File.OpenRead(path); binary.ReadExactly(header);
        Require(header[0] == 0x7f && header[1] == 'E' && header[2] == 'L' && header[3] == 'F' && header[4] == 2 && header[5] == 1 && header[18] == 62 && header[19] == 0, "Actual native input is not ELF64 little-endian x86_64.");
    }
    Require(Directory.GetDirectories(native).All(p => Path.GetFileName(p) == "linux-x64"), "Single-RID runner refuses additional native RID input directories.");
    return new { rid = "linux-x64", sourceSha256 = sourceHash, manifest = Guard(manifestPath), binaries = files.Select(e => Guard(Path.Combine(native, "linux-x64", e.GetProperty("name").GetString()!))).ToArray(), limit = "One actual core RID; optional engine packages remain managed-only; no six-RID distribution claim." };
}
