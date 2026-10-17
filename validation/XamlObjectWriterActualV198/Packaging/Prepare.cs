#:property PublishAot=false
#:property IsAotCompatible=false
#:property EnableTrimAnalyzer=false
#:property EnableNETAnalyzers=false
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

string harness = Path.GetFullPath(args[0]);
string original = Path.GetFullPath(args[1]);
string frozen = Path.Combine(harness, "Frozen");
Directory.CreateDirectory(frozen);
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
using var identity = JsonDocument.Parse(File.ReadAllText(Path.Combine(original, "records/frozen-caller-identity.json")));
var files = identity.RootElement.GetProperty("Files").EnumerateArray().Select(f => (path: f.GetProperty("Path").GetString()!, hash: f.GetProperty("Sha256").GetString()!))
    .Concat(identity.RootElement.GetProperty("Documents").EnumerateArray().Select(f => (path: f.GetProperty("Path").GetString()!, hash: f.GetProperty("Recorded").GetString()!))).Distinct().ToArray();
foreach (var file in files)
{
    if (Hash(file.path) != file.hash) throw new InvalidOperationException("Original frozen source/binary hash mismatch: " + file.path);
    string destination = Path.Combine(frozen, Path.GetRelativePath(original, file.path));
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(file.path, destination, false);
}
foreach (string file in new[] { "frozen-caller-identity.json", "genuine-final.json.gz", "source-capsule.tar.gz" })
    File.Copy(Path.Combine(original, "records", file), Path.Combine(frozen, file), false);
using var stream = File.OpenRead(Path.Combine(frozen, "genuine-final.json.gz"));
using var zipped = new GZipStream(stream, CompressionMode.Decompress);
using var corpus = JsonDocument.Parse(zipped);
var rows = corpus.RootElement.GetProperty("Rows").EnumerateArray().ToArray();
string[] ids = rows.Select(r => r.GetProperty("Id").GetString()!).ToArray();
int failures = rows.Count(r => r.GetProperty("Error").ValueKind != JsonValueKind.Null);
if (ids.Length != 200 || ids.Distinct(StringComparer.Ordinal).Count() != 200 || failures != 90) throw new InvalidOperationException("Canonical 200/110/90 count proof failed.");
File.WriteAllText(Path.Combine(frozen, "expected-case-ids.json"), JsonSerializer.Serialize(ids, new JsonSerializerOptions { WriteIndented = true }));
Directory.CreateDirectory(Path.Combine(harness, "records"));
File.WriteAllLines(Path.Combine(harness, "records/frozen-files.sha256"), Directory.GetFiles(frozen, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(p => Hash(p) + "  " + Path.GetRelativePath(frozen, p)));
Console.WriteLine("200 unique cases; 110 successful operations; 90 expected API failures. Fixed file list SHA256=" + Hash(Path.Combine(harness, "records/frozen-files.sha256")));
