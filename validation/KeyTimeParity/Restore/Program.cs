using System.IO.Compression;
using System.Security.Cryptography;

var root = Path.GetFullPath(args.Length == 1 ? args[0] : Directory.GetCurrentDirectory());
var manifest = Path.Combine(root, "validation/KeyTimeParity/compressed-evidence.sha256");
var count = 0;
foreach (var line in File.ReadAllLines(manifest))
{
    if (line.Length < 67 || line[64..66] != "  ") throw new InvalidDataException("Malformed evidence manifest.");
    var relative = line[66..];
    if (!relative.StartsWith("validation/KeyTimeParity/", StringComparison.Ordinal) &&
        !relative.StartsWith("validation/KeyTimeMetadata/", StringComparison.Ordinal))
        throw new InvalidDataException("Evidence path outside the two owned validation folders.");
    var path = Path.GetFullPath(Path.Combine(root, relative));
    if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        throw new InvalidDataException("Evidence path escapes the repository.");
    using var input = File.OpenRead(path + ".gz");
    using var compressed = new GZipStream(input, CompressionMode.Decompress);
    using var output = new MemoryStream();
    compressed.CopyTo(output);
    var bytes = output.ToArray();
    var expected = line[..64];
    if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(expected, StringComparison.Ordinal))
        throw new InvalidDataException("Compressed evidence hash mismatch: " + relative);
    if (File.Exists(path))
    {
        if (!Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))).Equals(expected, StringComparison.Ordinal))
            throw new InvalidDataException("Existing evidence differs; it was preserved: " + relative);
    }
    else
    {
        File.WriteAllBytes(path, bytes);
    }
    count++;
}
Console.WriteLine($"Verified/restored {count} losslessly compressed evidence records; existing bytes were preserved.");
