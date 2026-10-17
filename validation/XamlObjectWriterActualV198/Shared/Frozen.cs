using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class Frozen
{
    internal const string FileListHash = "047b11f05249af2b385f3005d0efa124418d723323cc7ff4543fa3a1d959eadf";
    internal const string OwnerListHash = "116475fd55189a972e30378bc71ffd7b30a9ad160aed07819adf7217d980b2fa";
    internal const string Caller = "XamlObjectWriterParity.CanonicalV186";
    internal const string CallerRelative = "Oracle/bin/Release/net10.0/XamlObjectWriterParity.CanonicalV186.dll";
    internal static readonly string[] Actors = ["System.Xaml", "WindowsBase", "System.Windows.Extensions", "System.Reflection.MetadataLoadContext"];
    internal static void Verify(string harness, string fixtures)
    {
        string list = Path.Combine(harness, "records/frozen-files.sha256");
        Guard.Require(Guard.Hash(list) == FileListHash, "Fixed frozen file-list SHA mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(harness, "records/product-source-owners.txt")) == OwnerListHash, "Fixed 16 writer files plus XamlException owner paths changed.");
        foreach (string row in File.ReadAllLines(list))
        {
            string hash = row[..64], file = row[66..];
            Guard.Require(Guard.Hash(Path.Combine(harness, "Frozen", file)) == hash, "Retained frozen byte changed: " + file);
            Guard.Require(Guard.Hash(Path.Combine(fixtures, file)) == hash, "Independent fixture byte changed: " + file);
        }
        string dll = Path.Combine(fixtures, CallerRelative), pdb = Path.ChangeExtension(dll, ".pdb");
        Guard.Require(Guard.Hash(dll) == "3bf9d7df26b2b31975ef09dc28642ad56d03962c2d2161a472260d613312dc01", "Original frozen caller SHA mismatch.");
        Guard.Require(Guard.Hash(pdb) == "6591eaf7f46e250d2a6f30f591aa8b4e1832ba6f1f1120e373655a1c991de8ed", "Original frozen PDB SHA mismatch.");
        Guard.Require(Guard.Mvid(dll) == "0b756ff6-a507-45b0-90a2-3874e95bb0d8", "Original frozen MVID mismatch.");
        Guard.Pair(dll, pdb);
        using var identity = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "frozen-caller-identity.json")));
        using var pe = new PEReader(File.OpenRead(dll));
        using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = symbols.GetMetadataReader();
        Guard.Require(Convert.ToHexStringLower(metadata.DebugMetadataHeader!.Id.AsSpan()) == identity.RootElement.GetProperty("PdbId").GetString(), "Exact original portable PDB identity mismatch.");
        var entries = pe.ReadDebugDirectory();
        var cv = pe.ReadCodeViewDebugDirectoryData(entries.Single(e => e.Type == DebugDirectoryEntryType.CodeView));
        var expected = identity.RootElement.GetProperty("DebugDirectory")[0];
        Guard.Require(cv.Path == expected.GetProperty("CodeView").GetProperty("Path").GetString() && cv.Age == expected.GetProperty("CodeView").GetProperty("Age").GetInt32() && cv.Guid.ToString() == expected.GetProperty("CodeView").GetProperty("Guid").GetString() && entries.Single(e => e.Type == DebugDirectoryEntryType.CodeView).Stamp == expected.GetProperty("Stamp").GetUInt32(), "Exact original CodeView path/age/GUID/stamp mismatch.");
        foreach (var document in identity.RootElement.GetProperty("Documents").EnumerateArray())
        {
            string path = document.GetProperty("Path").GetString()!;
            string relative = path[(path.IndexOf("/Oracle/", StringComparison.Ordinal) + 1)..];
            Guard.Require(Guard.Hash(Path.Combine(fixtures, relative)) == document.GetProperty("Recorded").GetString(), "Frozen PDB source-checksum mismatch: " + relative);
        }
    }
}
