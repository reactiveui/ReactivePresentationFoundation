using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class BaselineGuard
{
    private static readonly string[] Names = ["PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp"];

    // Root captures and seals this manifest from the authoritative original
    // cohort before building the candidate. Never substitute candidate hashes.
    internal static void Verify(string directory, string authoritativeManifest)
    {
        directory = Path.GetFullPath(directory);
        authoritativeManifest = Path.GetFullPath(authoritativeManifest);
        var lines = File.ReadAllLines(authoritativeManifest).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
        if (lines.Length != Names.Length) throw new InvalidDataException("Exactly eight original manifest rows required.");
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit)) throw new InvalidDataException("Malformed original manifest row.");
            var fileName = Path.GetFileName(parts[1].TrimStart('*'));
            if (!expected.TryAdd(fileName, parts[0].ToLowerInvariant())) throw new InvalidDataException("Duplicate original manifest row: " + fileName);
        }
        var inputs = Names.Select(name =>
        {
            var fileName = name + ".dll";
            var file = Path.Combine(directory, fileName);
            var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
            if (!expected.TryGetValue(fileName, out var originalHash) || actual != originalHash) throw new InvalidDataException("Authoritative original cohort mismatch: " + file);
            var identity = AssemblyName.GetAssemblyName(file);
            if (identity.Name != name) throw new InvalidDataException("Original cohort identity mismatch: " + file);
            return new { file, sha256 = actual, identity = identity.FullName };
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, actualOriginalBaseline = true, authoritativeManifest, manifestSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(authoritativeManifest))), inputs }));
    }
}
