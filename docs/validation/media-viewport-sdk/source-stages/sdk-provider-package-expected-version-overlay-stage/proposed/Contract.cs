using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

internal static class Contract
{
internal static string ValidationVersion { get; set; } = string.Empty;
internal const string BootstrapHash = "b701fa1bdae181efe20c12afd68ec38b3ffbcc6eb0afc23fbb82d19d42949fb7";
internal static readonly string[] ids = new[] { "RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Sdk" };

internal static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
internal static string HashFile(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
internal static object Guard(string path) => new { path = Path.GetFullPath(path), bytes = new FileInfo(path).Length, sha256 = HashFile(path) };
internal static string HashEntry(ZipArchiveEntry entry) { using var stream = entry.Open(); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
internal static void Match(ZipArchive zip, string name, string path) { Require(zip.GetEntry(name) is { } entry && HashEntry(entry) == HashFile(path), "Missing or differing package payload " + name); }
internal static object Assembly(ZipArchiveEntry entry, string expected)
{
    using var input = entry.Open(); using var copy = new MemoryStream(); input.CopyTo(copy); copy.Position = 0;
    using var pe = new PEReader(copy);
    Require(pe.HasMetadata && pe.PEHeaders.CorHeader is not null, "Payload lacks actual CLR metadata.");
    var metadata = pe.GetMetadataReader(); var definition = metadata.GetAssemblyDefinition(); var name = metadata.GetString(definition.Name);
    Require(name == expected, "CLR assembly identity differs: " + name);
    if (expected is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml") Require(definition.Version == new System.Version(10, 0, 0, 0), "WPF fixed assembly version differs.");
    return new { path = entry.FullName, name, version = definition.Version.ToString(), publicKey = Convert.ToHexStringLower(metadata.GetBlobBytes(definition.PublicKey)), sha256 = HashEntry(entry) };
}
internal static Dictionary<string, string> Snapshot(string root)
{
    var paths = new List<string>();
    foreach (var area in new[] { "src", "build", "scripts", "native", "assets/branding" }) paths.AddRange(Directory.GetFiles(Path.Combine(root, area), "*", SearchOption.AllDirectories).Where(p => !Path.GetRelativePath(root, p).Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj" or "target")));
    paths.AddRange(Directory.GetFiles(root, "*").Where(p => Path.GetFileName(p) is not "README.md"));
    return paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, HashFile, StringComparer.Ordinal);
}
}
