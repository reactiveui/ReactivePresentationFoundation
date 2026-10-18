using System.Security.Cryptography;

internal static class PinnedMetadataProfile
{
    private static readonly string[] ActualMain = ["RPF.Core.dll", "System.Xaml.dll", "WindowsBase.dll", "System.Windows.Input.Manipulations.dll", "PresentationCore.dll", "PresentationFramework.dll", "AngleSharp.dll", "ReactiveUI.Primitives.dll", "ReactiveUI.Primitives.Core.dll", "ReactiveUI.Disposables.dll"];
    private static readonly string[] GenuineRuntime = ["System.Xaml.dll", "WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll"];

    // This mode accepts only its hash-pinned physical inventory. The historical extract
    // mode and the raw contract extraction/comparison are deliberately unchanged.
    public static string[] Resolve(string[] args)
    {
        if (args.Length != 6)
            throw new ArgumentException("Use extract-profile <actual-main-v3164|genuine-reference-v3164|genuine-runtime4-v3164> <manifest.tsv> <manifest-sha256> <assembly-path> <full-type-name>.");
        var profile = args[1];
        if (profile is not ("actual-main-v3164" or "genuine-reference-v3164" or "genuine-runtime4-v3164"))
            throw new ArgumentException("Unknown explicit metadata profile: " + profile);
        var manifestBytes = File.ReadAllBytes(Path.GetFullPath(args[2]));
        RequireHash(manifestBytes, args[3], "manifest");
        var lines = System.Text.Encoding.UTF8.GetString(manifestBytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r').Split('\t')).ToArray();
        if (lines.Length < 4 || lines[0].Length != 2 || lines[0][0] != "profile" || lines[0][1] != profile ||
            lines[1].Length != 2 || lines[1][0] != "primary" || lines[2].Length != 2 || lines[2][0] != "core")
            throw new InvalidDataException("Invalid profile manifest header.");
        var primaryDirectory = CanonicalDirectory(lines[1][1]);
        var coreDirectory = CanonicalDirectory(lines[2][1]);
        if (primaryDirectory == coreDirectory) throw new InvalidDataException("Primary and core directories must differ.");
        var entries = new List<(string Role, string Path)>();
        var uniquePaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in lines.Skip(3))
        {
            if (row.Length != 3 || row[0] is not ("primary" or "core")) throw new InvalidDataException("Invalid inventory row.");
            var path = Path.GetFullPath(row[2]);
            var directory = row[0] == "primary" ? primaryDirectory : coreDirectory;
            if (row[2] != path || Path.GetDirectoryName(path) != directory || Path.GetExtension(path) != ".dll" || !uniquePaths.Add(path))
                throw new InvalidDataException("Non-canonical, duplicate, or out-of-directory DLL inventory row: " + row[2]);
            RequireHash(File.ReadAllBytes(path), row[1], path);
            entries.Add((row[0], path));
        }
        var primary = entries.Where(e => e.Role == "primary").Select(e => e.Path).ToArray();
        var core = entries.Where(e => e.Role == "core").Select(e => e.Path).ToArray();
        RequireInventory(core.Select(Path.GetFileName), Directory.GetFiles(coreDirectory, "*.dll").Select(Path.GetFileName), "complete core reference inventory");
        if (!core.Any(path => Path.GetFileName(path) == "System.Runtime.dll")) throw new InvalidDataException("Pinned core System.Runtime.dll required.");
        switch (profile)
        {
            case "actual-main-v3164":
                RequireInventory(primary.Select(Path.GetFileName), ActualMain, "actual main ten-DLL inventory");
                break;
            case "genuine-runtime4-v3164":
                RequireInventory(primary.Select(Path.GetFileName), GenuineRuntime, "genuine runtime four-DLL inventory");
                RequireInventory(primary.Select(Path.GetFileName), Directory.GetFiles(primaryDirectory, "*.dll").Select(Path.GetFileName), "physical genuine runtime directory inventory");
                break;
            case "genuine-reference-v3164":
                RequireInventory(primary.Select(Path.GetFileName), Directory.GetFiles(primaryDirectory, "*.dll").Select(Path.GetFileName), "complete genuine desktop reference inventory");
                foreach (var required in GenuineRuntime)
                    if (!primary.Any(path => Path.GetFileName(path) == required)) throw new InvalidDataException("Missing genuine desktop reference: " + required);
                break;
        }
        var target = Path.GetFullPath(args[4]);
        if (!primary.Contains(target, StringComparer.Ordinal)) throw new InvalidDataException("Extraction target must be a pinned primary DLL.");
        // Primary DLLs precede same-named core facades. No environment, desktop,
        // runtime, working-directory, or unlisted sibling DLL fallback is supplied.
        return primary.Concat(core).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(group => group.First()).ToArray();
    }

    private static string CanonicalDirectory(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (full != directory || !Directory.Exists(full)) throw new InvalidDataException("Existing canonical directory required: " + directory);
        return full;
    }

    private static void RequireHash(byte[] bytes, string expected, string source)
    {
        if (expected.Length != 64 || expected.Any(c => c is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')) ||
            Convert.ToHexStringLower(SHA256.HashData(bytes)) != expected)
            throw new InvalidDataException("SHA-256 mismatch or noncanonical hash: " + source);
    }

    private static void RequireInventory(IEnumerable<string?> actual, IEnumerable<string?> expected, string description)
    {
        var names = actual.ToArray();
        if (names.Length == 0 || names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length ||
            !names.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal))
            throw new InvalidDataException("Profile requires exact " + description + ".");
    }
}
