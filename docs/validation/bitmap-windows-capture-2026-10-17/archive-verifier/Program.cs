using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
static void Require(bool condition, string diagnostic) { if (!condition) throw new InvalidDataException(diagnostic); }
static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
static string SafeRelative(string raw) {
 var name = raw.Replace('\\','/');
 Require(name.Length > 0 && !name.StartsWith('/') && !name.Contains(':') && !name.Contains('\0'), "rooted/invalid entry");
 Require(name.TrimEnd('/').Split('/').All(p => p.Length > 0 && p != "." && p != ".."), "traversal/empty entry");
 return name;
}
Require(args.Length == 3, "ZIP CHECKSUM NEW_DESTINATION");
var zip = Path.GetFullPath(args[0]);
var expected = File.ReadAllText(args[1]).Trim();
Require(expected.Length == 64 && expected.All(Uri.IsHexDigit) && Hash(zip).Equals(expected, StringComparison.OrdinalIgnoreCase), "ZIP checksum mismatch");
var destination = Path.GetFullPath(args[2]);
Require(!Directory.Exists(destination) && !File.Exists(destination), "destination exists");
using var archive = ZipFile.OpenRead(zip);
Require(archive.Entries.Count is > 0 and <= 10000, "entry count");
long total = 0;
var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var roots = new HashSet<string>(StringComparer.Ordinal);
foreach (var entry in archive.Entries) {
 var name = SafeRelative(entry.FullName);
 Require(names.Add(name.TrimEnd('/')), "duplicate/case-colliding entry");
 Require(((entry.ExternalAttributes >> 16) & 0xF000) != 0xA000, "symbolic link entry");
 Require(entry.Length <= 64L * 1024 * 1024 && (total += entry.Length) <= 256L * 1024 * 1024, "size bound");
 roots.Add(name.Split('/')[0]);
}
Require(roots.Count == 1 && roots.Single().StartsWith("RPF-WindowsCapture-", StringComparison.Ordinal), "unexpected roots");
Directory.CreateDirectory(destination);
foreach (var entry in archive.Entries) {
 var name = SafeRelative(entry.FullName);
 var target = Path.GetFullPath(Path.Combine(destination, name));
 Require(target.StartsWith(destination + Path.DirectorySeparatorChar, StringComparison.Ordinal), "entry escape");
 if (name.EndsWith('/')) Directory.CreateDirectory(target);
 else { Directory.CreateDirectory(Path.GetDirectoryName(target)!); entry.ExtractToFile(target, false); }
}
var root = Path.Combine(destination, roots.Single());
using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "artifact-manifest.json")));
var guarded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var item in manifest.RootElement.EnumerateArray()) {
 var relative = SafeRelative(item.GetProperty("path").GetString()!);
 Require(!relative.EndsWith('/') && guarded.Add(relative), "duplicate manifest entry");
 var path = Path.Combine(root, relative);
 Require(File.Exists(path) && new FileInfo(path).Length == item.GetProperty("bytes").GetInt64(), "manifest file/size mismatch: " + relative);
 Require(Hash(path).Equals(item.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase), "manifest hash mismatch: " + relative);
}
var actual = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(root,p).Replace('\\','/')).Where(p => p != "artifact-manifest.json").ToHashSet(StringComparer.OrdinalIgnoreCase);
Require(guarded.SetEquals(actual), "manifest file set mismatch");
var receipt = new { verified = true, zip, sha256 = Hash(zip), entries = archive.Entries.Count, uncompressedBytes = total, guardedFiles = guarded.Count, root };
File.WriteAllText("/tmp/bitmap-windows-review-v828/archive-verification.json", JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(receipt));
