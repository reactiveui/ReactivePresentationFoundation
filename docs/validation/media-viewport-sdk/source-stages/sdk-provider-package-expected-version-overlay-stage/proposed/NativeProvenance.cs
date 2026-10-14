using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

using static Contract;
internal static class NativeProvenance
{
internal static object ValidateNative(string source, string native)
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

}
