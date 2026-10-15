using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Pass the inventory directory and a new output directory.");
var inputDirectory = Path.GetFullPath(args[0]);
var outputDirectory = Path.GetFullPath(args[1]);
if (Directory.Exists(outputDirectory) || File.Exists(outputDirectory)) throw new IOException("Output must not already exist.");
using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(inputDirectory, "archives.json")));
var rows = manifest.RootElement.GetProperty("files").EnumerateArray().ToArray();
foreach (var row in rows)
{
    var archive = Under(inputDirectory, row.GetProperty("archivePath").GetString()!);
    Verify(archive, row.GetProperty("archiveBytes").GetInt64(), row.GetProperty("archiveSha256").GetString()!);
}
Directory.CreateDirectory(outputDirectory);
foreach (var row in rows)
{
    var archive = Under(inputDirectory, row.GetProperty("archivePath").GetString()!);
    var destination = Under(outputDirectory, row.GetProperty("originalPath").GetString()!);
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    using (var compressed = new MemoryStream(Convert.FromBase64String(File.ReadAllText(archive))))
    using (var gzip = new GZipStream(compressed, CompressionMode.Decompress))
    using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write)) gzip.CopyTo(output);
    Verify(destination, row.GetProperty("originalBytes").GetInt64(), row.GetProperty("originalSha256").GetString()!);
    Console.WriteLine(row.GetProperty("originalPath").GetString());
}

static string Under(string root, string relative)
{
    var path = Path.GetFullPath(Path.Combine(root, relative));
    var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
    if (!path.StartsWith(prefix, StringComparison.Ordinal)) throw new InvalidDataException("Archive path escapes its directory.");
    return path;
}

static void Verify(string path, long expectedBytes, string expectedSha256)
{
    using var stream = File.OpenRead(path);
    if (stream.Length != expectedBytes || !Convert.ToHexStringLower(SHA256.HashData(stream)).Equals(expectedSha256, StringComparison.Ordinal)) throw new InvalidDataException("Hash/length mismatch: " + path);
}
