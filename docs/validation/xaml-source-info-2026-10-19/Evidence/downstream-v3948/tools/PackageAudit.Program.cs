using System.IO.Compression;
using System.Security.Cryptography;

if (args.Length != 3)
{
    Console.Error.WriteLine("usage: PackageAudit <package.nupkg> <extract-directory> <actor-root>");
    return 64;
}

var packagePath = Path.GetFullPath(args[0]);
var extractRoot = Path.GetFullPath(args[1]);
var actorRoot = Path.GetFullPath(args[2]);
var frameworks = new[] { "net8.0", "net9.0", "net10.0", "net11.0" };
var cultures = new[] { "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant" };

Directory.CreateDirectory(extractRoot);
using var archive = ZipFile.OpenRead(packagePath);
var seen = new HashSet<string>(StringComparer.Ordinal);
var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
var index = 0;
foreach (var entry in archive.Entries)
{
    index++;
    if (!seen.Add(entry.FullName))
    {
        Console.Error.WriteLine($"duplicate_entry={entry.FullName}");
        return 65;
    }

    string hash;
    using (var stream = entry.Open())
    {
        hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    hashes[entry.FullName] = hash;
    Console.WriteLine($"ENTRY\t{index:D3}\t{entry.FullName}\t{entry.Length}\t{hash}");
    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
    {
        continue;
    }

    var destination = Path.GetFullPath(Path.Combine(extractRoot, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
    if (!destination.StartsWith(extractRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
    {
        Console.Error.WriteLine($"unsafe_entry={entry.FullName}");
        return 66;
    }

    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    using var source = entry.Open();
    using var target = File.Create(destination);
    source.CopyTo(target);
}

var expectedLib = new HashSet<string>(StringComparer.Ordinal);
foreach (var framework in frameworks)
{
    expectedLib.Add($"lib/{framework}/PresentationCore.dll");
    expectedLib.Add($"lib/{framework}/PresentationCore.xml");
    foreach (var culture in cultures)
    {
        expectedLib.Add($"lib/{framework}/{culture}/PresentationCore.resources.dll");
    }
}

var actualLib = seen.Where(static path => path.StartsWith("lib/", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
var missingLib = expectedLib.Except(actualLib, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
var extraLib = actualLib.Except(expectedLib, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
foreach (var path in missingLib)
{
    Console.WriteLine($"MISSING_LIB\t{path}");
}

foreach (var path in extraLib)
{
    Console.WriteLine($"EXTRA_LIB\t{path}");
}

var actorMismatches = 0;
foreach (var framework in frameworks)
{
    foreach (var fileName in new[] { "PresentationCore.dll", "PresentationCore.xml" })
    {
        var archivePath = $"lib/{framework}/{fileName}";
        var actorPath = Path.Combine(actorRoot, framework, fileName);
        var actorHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(actorPath))).ToLowerInvariant();
        var archiveHash = hashes.GetValueOrDefault(archivePath, "missing");
        var equal = string.Equals(actorHash, archiveHash, StringComparison.Ordinal);
        if (!equal)
        {
            actorMismatches++;
        }

        Console.WriteLine($"ACTOR\t{framework}\t{fileName}\tarchive={archiveHash}\tsealed={actorHash}\tequal={equal.ToString().ToLowerInvariant()}");
    }
}

var readmeHash = hashes.GetValueOrDefault("README.md", "missing");
var pdbCount = seen.Count(static path => path.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase));
Console.WriteLine($"SUMMARY\tentries={seen.Count}\tlib={actualLib.Count}\tprimary=8\tsatellites={actualLib.Count - 8}\tmissing_lib={missingLib.Length}\textra_lib={extraLib.Length}\tactor_mismatches={actorMismatches}\tpdb={pdbCount}\treadme_sha256={readmeHash}");
return missingLib.Length == 0 && extraLib.Length == 0 && actorMismatches == 0 && pdbCount == 0 ? 0 : 1;
