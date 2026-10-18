using System.Security.Cryptography;

internal static class PinnedMetadataProfile
{
    private static readonly string[] ActualMain = ["RPF.Core.dll", "System.Xaml.dll", "WindowsBase.dll", "System.Windows.Input.Manipulations.dll", "PresentationCore.dll", "PresentationFramework.dll", "AngleSharp.dll", "ReactiveUI.Primitives.dll", "ReactiveUI.Primitives.Core.dll", "ReactiveUI.Disposables.dll"];
    private static readonly string[] GenuineRuntime = ["System.Xaml.dll", "WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll"];

    // This mode accepts only its hash-pinned physical inventory. The historical extract
    // mode and the raw contract extraction/comparison are deliberately unchanged.
    public static string[] Resolve(string[] args)
    {
        if (args.Length == 6 && args[1] is "actual-abstract-contracts-v3340" or "genuine-reference-v3340" or "genuine-runtime-owners-v3340")
            return ResolveOwners(args);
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

    private static string[] ResolveOwners(string[] args)
    {
        var profile = args[1];
        var manifestBytes = File.ReadAllBytes(Path.GetFullPath(args[2]));
        RequireHash(manifestBytes, args[3], "root-reviewed owner manifest");
        var rows = System.Text.Encoding.UTF8.GetString(manifestBytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r').Split('\t')).ToArray();
        if (rows.Length < 4 || rows[0].Length != 2 || rows[0][0] != "profile" || rows[0][1] != profile ||
            rows[1].Length != 2 || rows[1][0] != "primary" || rows[2].Length != 2 || rows[2][0] != "core")
            throw new InvalidDataException("Invalid owner manifest header.");
        var primaryDirectory = CanonicalDirectory(rows[1][1]);
        var coreDirectory = CanonicalDirectory(rows[2][1]);
        if (primaryDirectory == coreDirectory) throw new InvalidDataException("Primary and core directories must differ.");
        var entries = new List<(string Role, string Path)>();
        var uniquePaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows.Skip(3))
        {
            if (row.Length != 3 || row[0] is not ("primary" or "core")) throw new InvalidDataException("Invalid owner inventory row.");
            var path = Path.GetFullPath(row[2]);
            if (row[2] != path || Path.GetDirectoryName(path) != (row[0] == "primary" ? primaryDirectory : coreDirectory) ||
                Path.GetExtension(path) != ".dll" || !uniquePaths.Add(path))
                throw new InvalidDataException("Non-canonical, duplicate, or out-of-directory owner DLL: " + row[2]);
            RequireHash(File.ReadAllBytes(path), row[1], path);
            var identity = System.Reflection.AssemblyName.GetAssemblyName(path);
            if (identity.Name != Path.GetFileNameWithoutExtension(path))
                throw new InvalidDataException("Physical file must have its genuine explicit assembly owner name: " + path);
            entries.Add((row[0], path));
        }
        var primary = entries.Where(entry => entry.Role == "primary").Select(entry => entry.Path).ToArray();
        var core = entries.Where(entry => entry.Role == "core").Select(entry => entry.Path).ToArray();
        // Authority is this reviewed manifest, not a directory enumeration. Retain the
        // original complete official core inventory's names and hashes verbatim.
        var expectedCore = ReadRetainedInventory("genuine-reference.tsv", "core");
        RequireInventory(core.Select(Path.GetFileName), expectedCore.Keys, "retained official core reference inventory");
        foreach (var path in core) RequireHash(File.ReadAllBytes(path), expectedCore[Path.GetFileName(path)], path);
        string[] addedOwners = ["UIAutomationTypes.dll", "UIAutomationClient.dll", "UIAutomationProvider.dll", "ReachFramework.dll", "System.Printing.dll"];
        var names = primary.Select(path => Path.GetFileName(path)).ToArray();
        if (profile == "genuine-reference-v3340")
        {
            var official = ReadRetainedInventory("genuine-reference.tsv", "primary");
            RequireInventory(names, official.Keys, "retained official desktop reference inventory");
            foreach (var path in primary) RequireHash(File.ReadAllBytes(path), official[Path.GetFileName(path)], path);
        }
        else
        {
            var required = profile == "actual-abstract-contracts-v3340" ? ActualMain.Take(6).Concat(addedOwners).ToArray() : GenuineRuntime.Concat(addedOwners).ToArray();
            var optional = profile == "actual-abstract-contracts-v3340" ? ActualMain.Skip(6).ToArray() : new[] { "System.Windows.Input.Manipulations.dll" };
            if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length || required.Any(name => !names.Contains(name, StringComparer.Ordinal)) || names.Any(name => !required.Contains(name, StringComparer.Ordinal) && !optional.Contains(name, StringComparer.Ordinal)))
                throw new InvalidDataException("Owner profile requires its explicit genuine owner closure; only named optional dependencies are admitted.");
            if (profile == "genuine-runtime-owners-v3340")
            {
                // Existing runtime-four SHA authority is retained; added runtime owner
                // hashes must be filled from the official package by root in the new manifest.
                var official = ReadRetainedInventory("genuine-runtime4.tsv", "primary");
                foreach (var path in primary.Where(path => official.ContainsKey(Path.GetFileName(path))))
                    RequireHash(File.ReadAllBytes(path), official[Path.GetFileName(path)], path);
            }
        }
        var target = Path.GetFullPath(args[4]);
        if (args[4] != target || !primary.Contains(target, StringComparer.Ordinal)) throw new InvalidDataException("Target must be a canonical pinned primary DLL.");
        return primary.Concat(core).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(group => group.First()).ToArray();
    }

    private static Dictionary<string, string> ReadRetainedInventory(string name, string role)
    {
        // Files are copied to the output by the project. Each retained authority file
        // has a source-pinned SHA, so replacing it cannot expand accepted authority.
        var expected = name == "genuine-reference.tsv" ? "74a8b86dea27e199b0a5b8785c82eb269821cba5c5efb25bf560b3e87bc3cae3" : "41b6d098d21813d4e717e49d7f832264e6b176ae72b1b684f46b122b13290bea";
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "authority", name));
        RequireHash(bytes, expected, "retained " + name);
        return System.Text.Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r').Split('\t')).Where(row => row.Length == 3 && row[0] == role)
            .ToDictionary(row => Path.GetFileName(row[2]), row => row[1], StringComparer.Ordinal);
    }

    public static byte[] ReadPinnedPrimaryBytes(string[] args)
    {
        Resolve(args);
        var manifestBytes = File.ReadAllBytes(Path.GetFullPath(args[2]));
        RequireHash(manifestBytes, args[3], "owner manifest for selected bytes");
        var target = Path.GetFullPath(args[4]);
        var row = System.Text.Encoding.UTF8.GetString(manifestBytes).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r').Split('\t'))
            .Single(entry => entry.Length == 3 && entry[0] == "primary" && entry[2] == target);
        var bytes = File.ReadAllBytes(target);
        RequireHash(bytes, row[1], target);
        return bytes;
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
