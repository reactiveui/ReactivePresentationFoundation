// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace GeometryHitTestResultParity;

/// <summary>Validates selectors, coverage, packages, feeds, and resolved references.</summary>
internal static class Program
{
    /// <summary>The minimum accepted line and branch percentage.</summary>
    private const decimal CoverageThreshold = 98M;

    /// <summary>The percentage multiplier.</summary>
    private const decimal PercentageMultiplier = 100M;

    /// <summary>The exit code for malformed command input.</summary>
    private const int InvalidInputExitCode = 2;

    /// <summary>The common command receipt key.</summary>
    private const string CommandKey = "command";

    /// <summary>The common success receipt key.</summary>
    private const string SuccessKey = "success";

    /// <summary>The number of hexadecimal characters in a SHA-256 digest.</summary>
    private const int Sha256Length = 64;

    /// <summary>The separator width in a SHA-256 manifest.</summary>
    private const int ManifestSeparatorLength = 2;

    /// <summary>The number of keys in one selector row.</summary>
    private const int SelectorRowKeyCount = 2;

    /// <summary>The product source selector.</summary>
    private static readonly string[] ProductRows =
    [
        "src/RPF.PresentationCore/Media/GeometryHitTestResult.cs",
        "src/RPF.PresentationCore/HitTestResult.cs",
    ];

    /// <summary>The tool source selector.</summary>
    private static readonly string[] ToolRows =
    [
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Program.cs",
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Inspector.cs",
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Inspector.Decoder.cs",
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Inspector.SelfTest.cs",
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Inspector.Support.cs",
        "validation/GeometryHitTestResultParityV3879/MetadataInspector/Inspector.TypeProvider.cs",
        "validation/GeometryHitTestResultParityV3879/DeliveryGate/Program.cs",
    ];

    /// <summary>The required package target frameworks.</summary>
    private static readonly string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];

    /// <summary>JSON settings shared by all receipts.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Runs one delivery command.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>Zero for acceptance, one for a failed gate, or two for invalid input.</returns>
    internal static int Main(string[] args)
    {
        try
        {
            return Dispatch(args);
        }
        catch (Exception exception)
        {
            Report(exception);
            return InvalidInputExitCode;
        }
    }

    /// <summary>Dispatches a validated command shape.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>The command exit code.</returns>
    private static int Dispatch(string[] args)
    {
        return args switch
        {
            ["selector", var selector, var receipt] => Selector(selector, receipt),
            ["coverage", var selector, var report, var receipt] => Coverage(selector, report, receipt),
            ["package", var package, var version, var receipt] => Package(package, version, receipt),
            ["references", var references, var assets, var root, var version, var receipt]
                => References(references, assets, root, version, receipt),
            ["feed", var directory, var manifest, var receipt] => Feed(directory, manifest, receipt),
            _ => throw new ArgumentException(Usage()),
        };
    }

    /// <summary>Returns the command usage text.</summary>
    /// <returns>The command usage text.</returns>
    private static string Usage()
    {
        return "Usage: selector <changed-lines.json> <new-receipt.json> | " +
            "coverage <changed-lines.json> <cobertura.xml> <new-receipt.json> | " +
            "package <candidate.nupkg> <version> <new-receipt.json> | " +
            "references <resolved.txt> <assets.json> <allowed-root> <version> <new-receipt.json> | " +
            "feed <feed-directory> <sha256-manifest> <new-receipt.json>";
    }

    /// <summary>Validates an exact product or tool selector.</summary>
    /// <param name="selectorPath">The selector path.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int Selector(string selectorPath, string receiptPath)
    {
        var rows = ReadSelector(selectorPath, out var profile);
        var receipt = StartReceipt("selector", profile, true);
        receipt[nameof(selectorPath)] = Path.GetFullPath(selectorPath);
        receipt["selectorSha256"] = Hash(selectorPath);
        receipt[nameof(rows)] = JsonSerializer.SerializeToNode(rows);
        receipt["rule"] = "Exact ordered profile rows; ranges must be JSON null.";
        return Finish(receiptPath, true, receipt);
    }

    /// <summary>Validates whole-file line and branch coverage.</summary>
    /// <param name="selectorPath">The selector path.</param>
    /// <param name="reportPath">The Cobertura report path.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int Coverage(string selectorPath, string reportPath, string receiptPath)
    {
        var rows = ReadSelector(selectorPath, out var profile);
        var document = XDocument.Load(reportPath, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
        var fileResults = new JsonArray();
        var union = new int[4];
        var success = true;
        foreach (var row in rows)
        {
            var result = Calculate(document, row);
            Add(union, result);
            success &= Passes(result);
            fileResults.Add(CoverageNode(row, result));
        }

        success &= Passes(union);
        var receipt = StartReceipt("coverage", profile, success);
        receipt["selectorSha256"] = Hash(selectorPath);
        receipt["reportSha256"] = Hash(reportPath);
        receipt["threshold"] = CoverageThreshold;
        receipt["files"] = fileResults;
        receipt[nameof(union)] = CoverageNode("<union>", union);
        return Finish(receiptPath, success, receipt);
    }

    /// <summary>Validates the candidate package layout and identity.</summary>
    /// <param name="packagePath">The package path.</param>
    /// <param name="expectedVersion">The expected package version.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int Package(string packagePath, string expectedVersion, string receiptPath)
    {
        using var archive = ZipFile.OpenRead(packagePath);
        var entries = ReadEntries(archive);
        var frameworkChecks = CheckFrameworks(entries);
        var nuspec = ReadNuspec(archive);
        var id = RequiredElement(nuspec, "id");
        var version = RequiredElement(nuspec, "version");
        var readmeCount = CountEqual(entries, "README.md");
        var forbidden = FindForbiddenEntries(entries);
        var success = id == "RPF.PresentationCore" && version == expectedVersion;
        success &= FrameworksPass(frameworkChecks) && readmeCount == 1 && forbidden.Count == 0;
        var receipt = new JsonObject
        {
            [CommandKey] = "package",
            [SuccessKey] = success,
            ["path"] = Path.GetFullPath(packagePath),
            ["sha256"] = Hash(packagePath),
            [nameof(id)] = id,
            [nameof(version)] = version,
            [nameof(expectedVersion)] = expectedVersion,
            [nameof(frameworkChecks)] = frameworkChecks,
            [nameof(readmeCount)] = readmeCount,
            [nameof(forbidden)] = JsonSerializer.SerializeToNode(forbidden),
            [nameof(entries)] = JsonSerializer.SerializeToNode(entries),
        };
        return Finish(receiptPath, success, receipt);
    }

    /// <summary>Validates the candidate resolved-reference closure.</summary>
    /// <param name="referencesPath">The resolved-reference list.</param>
    /// <param name="assetsPath">The project assets path.</param>
    /// <param name="allowedRoot">The only permitted package root.</param>
    /// <param name="expectedVersion">The expected candidate version.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int References(
        string referencesPath,
        string assetsPath,
        string allowedRoot,
        string expectedVersion,
        string receiptPath)
    {
        var root = NormalizeRoot(allowedRoot);
        var references = ReadReferencePaths(referencesPath);
        var candidate = FindPresentationCore(references);
        var forbidden = FindForbiddenReferences(references);
        var expectedLibrary = $"RPF.PresentationCore/{expectedVersion}";
        var libraryPresent = AssetsContain(assetsPath, expectedLibrary);
        var allowed = candidate.Count == 1 && candidate[0].StartsWith(root, StringComparison.Ordinal);
        var success = allowed && forbidden.Count == 0 && libraryPresent;
        var receipt = new JsonObject
        {
            [CommandKey] = "references",
            [SuccessKey] = success,
            ["referencesSha256"] = Hash(referencesPath),
            ["assetsSha256"] = Hash(assetsPath),
            [nameof(allowedRoot)] = root,
            [nameof(expectedLibrary)] = expectedLibrary,
            [nameof(libraryPresent)] = libraryPresent,
            ["presentationCore"] = JsonSerializer.SerializeToNode(candidate),
            [nameof(forbidden)] = JsonSerializer.SerializeToNode(forbidden),
            [nameof(references)] = JsonSerializer.SerializeToNode(references),
        };
        return Finish(receiptPath, success, receipt);
    }

    /// <summary>Validates every package in a local feed against its manifest.</summary>
    /// <param name="directoryPath">The feed directory.</param>
    /// <param name="manifestPath">The SHA-256 manifest path.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int Feed(string directoryPath, string manifestPath, string receiptPath)
    {
        var root = Path.GetFullPath(directoryPath);
        var expected = ReadManifest(manifestPath);
        var actual = ReadFeed(root);
        var candidatePresent = ContainsCandidatePackage(actual);
        var success = expected.Count > 0 && EqualOrdinal(expected, actual) && candidatePresent;
        var receipt = new JsonObject
        {
            [CommandKey] = "feed",
            [SuccessKey] = success,
            ["directory"] = root,
            ["manifestSha256"] = Hash(manifestPath),
            [nameof(expected)] = JsonSerializer.SerializeToNode(expected),
            [nameof(actual)] = JsonSerializer.SerializeToNode(actual),
        };
        return Finish(receiptPath, success, receipt);
    }

    /// <summary>Reads and identifies one exact selector profile.</summary>
    /// <param name="path">The selector path.</param>
    /// <param name="profile">The identified profile.</param>
    /// <returns>The two ordered paths.</returns>
    private static string[] ReadSelector(string path, out string profile)
    {
        var root = JsonNode.Parse(File.ReadAllText(path))?.AsObject();
        if (root is null || root.Count != 1)
        {
            throw new InvalidDataException("Selector root must contain only files.");
        }

        var filesNode = root["files"]
            ?? throw new InvalidDataException("Selector files are missing.");
        var files = filesNode.AsArray();

        var rows = ReadSelectorRows(files);
        profile = IdentifyProfile(rows);
        return rows;
    }

    /// <summary>Reads two exact whole-file rows.</summary>
    /// <param name="files">The selector rows.</param>
    /// <returns>The selected paths.</returns>
    private static string[] ReadSelectorRows(JsonArray files)
    {
        var rows = new string[files.Count];
        for (var index = 0; index < files.Count; index++)
        {
            var row = files[index]?.AsObject();
            if (row is null || row.Count != SelectorRowKeyCount || row["ranges"] is not null)
            {
                throw new InvalidDataException("Each row must contain path and a null ranges value.");
            }

            rows[index] = row["path"]?.GetValue<string>()
                ?? throw new InvalidDataException("Selector path is missing.");
        }

        return rows;
    }

    /// <summary>Identifies the exact product or tool selector.</summary>
    /// <param name="rows">The selected paths.</param>
    /// <returns>The profile name.</returns>
    private static string IdentifyProfile(string[] rows)
    {
        if (EqualOrdinal(rows, ProductRows))
        {
            return "product";
        }

        if (EqualOrdinal(rows, ToolRows))
        {
            return "tools";
        }

        throw new InvalidDataException("Selector is neither the exact product nor tool profile.");
    }

    /// <summary>Calculates exact coverage for one selected source.</summary>
    /// <param name="document">The Cobertura document.</param>
    /// <param name="selectedPath">The selected repository path.</param>
    /// <returns>Covered lines, valid lines, covered branches, and valid branches.</returns>
    private static int[] Calculate(XDocument document, string selectedPath)
    {
        var linesByNumber = new Dictionary<int, XElement>();
        foreach (var element in document.Descendants("class"))
        {
            AddClassLines(element, selectedPath, linesByNumber);
        }

        if (linesByNumber.Count == 0)
        {
            throw new InvalidDataException($"Coverage report has no class for {selectedPath}.");
        }

        return CountCoverage(linesByNumber);
    }

    /// <summary>Adds matching class lines, retaining the highest hit count per line.</summary>
    /// <param name="element">The class element.</param>
    /// <param name="selectedPath">The selected repository path.</param>
    /// <param name="lines">The collected lines.</param>
    private static void AddClassLines(XElement element, string selectedPath, Dictionary<int, XElement> lines)
    {
        var filename = element.Attribute("filename")?.Value.Replace('\\', '/');
        if (filename is null || !PathMatches(filename, selectedPath))
        {
            return;
        }

        foreach (var line in element.Descendants("line"))
        {
            var number = RequiredInteger(line, "number");
            if (!lines.TryGetValue(number, out var prior) || Hits(line) > Hits(prior))
            {
                lines[number] = line;
            }
        }
    }

    /// <summary>Counts covered and valid lines and branches.</summary>
    /// <param name="lines">The unique executable lines.</param>
    /// <returns>The four coverage counters.</returns>
    private static int[] CountCoverage(Dictionary<int, XElement> lines)
    {
        var result = new int[4];
        result[1] = lines.Count;
        foreach (var pair in lines)
        {
            var line = pair.Value;
            if (Hits(line) > 0)
            {
                result[0]++;
            }

            AddBranchCoverage(line, result);
        }

        return result;
    }

    /// <summary>Adds one branch line's condition coverage.</summary>
    /// <param name="line">The line element.</param>
    /// <param name="result">The coverage counters.</param>
    private static void AddBranchCoverage(XElement line, int[] result)
    {
        if (!string.Equals(line.Attribute("branch")?.Value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var value = line.Attribute("condition-coverage")?.Value
            ?? throw new InvalidDataException("Branch line has no condition-coverage value.");

        var open = value.IndexOf('(');
        var slash = value.IndexOf('/', open + 1);
        var close = value.IndexOf(')', slash + 1);
        if (open < 0 || slash < 0 || close < 0)
        {
            throw new InvalidDataException($"Invalid condition-coverage value: {value}");
        }

        result[2] += int.Parse(value.AsSpan(open + 1, slash - open - 1), CultureInfo.InvariantCulture);
        result[3] += int.Parse(value.AsSpan(slash + 1, close - slash - 1), CultureInfo.InvariantCulture);
    }

    /// <summary>Creates a coverage receipt object.</summary>
    /// <param name="path">The source path.</param>
    /// <param name="result">The coverage counters.</param>
    /// <returns>The coverage JSON node.</returns>
    private static JsonObject CoverageNode(string path, int[] result)
    {
        return new JsonObject
        {
            [nameof(path)] = path,
            ["linesCovered"] = result[0],
            ["linesValid"] = result[1],
            ["branchesCovered"] = result[2],
            ["branchesValid"] = result[3],
            ["linePercent"] = Percentage(result[0], result[1]),
            ["branchPercent"] = result[3] == 0 ? null : Percentage(result[2], result[3]),
        };
    }

    /// <summary>Tests coverage counters against the threshold.</summary>
    /// <param name="result">The coverage counters.</param>
    /// <returns>True when the counters pass.</returns>
    private static bool Passes(int[] result)
    {
        var linePass = Percentage(result[0], result[1]) >= CoverageThreshold;
        var branchPass = result[3] == 0 || Percentage(result[2], result[3]) >= CoverageThreshold;
        return linePass && branchPass;
    }

    /// <summary>Adds four coverage counters.</summary>
    /// <param name="target">The target counters.</param>
    /// <param name="source">The counters to add.</param>
    private static void Add(int[] target, int[] source)
    {
        for (var index = 0; index < target.Length; index++)
        {
            target[index] += source[index];
        }
    }

    /// <summary>Calculates a percentage.</summary>
    /// <param name="covered">The covered count.</param>
    /// <param name="total">The valid count.</param>
    /// <returns>The percentage.</returns>
    private static decimal Percentage(int covered, int total)
    {
        return PercentageMultiplier * covered / total;
    }

    /// <summary>Tests a report filename against an exact repository path.</summary>
    /// <param name="filename">The report filename.</param>
    /// <param name="selectedPath">The selected path.</param>
    /// <returns>True when the paths identify the same repository file.</returns>
    private static bool PathMatches(string filename, string selectedPath)
    {
        return filename.Equals(selectedPath, StringComparison.Ordinal) ||
            filename.EndsWith($"/{selectedPath}", StringComparison.Ordinal);
    }

    /// <summary>Reads a required integer XML attribute.</summary>
    /// <param name="element">The XML element.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The parsed integer.</returns>
    private static int RequiredInteger(XElement element, string name)
    {
        var value = element.Attribute(name)?.Value
            ?? throw new InvalidDataException($"Coverage {name} is missing.");
        return int.Parse(value, CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a coverage hit count.</summary>
    /// <param name="line">The line element.</param>
    /// <returns>The hit count.</returns>
    private static int Hits(XElement line)
    {
        return int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads and sorts package entry names.</summary>
    /// <param name="archive">The package archive.</param>
    /// <returns>The normalized entry names.</returns>
    private static List<string> ReadEntries(ZipArchive archive)
    {
        var result = new List<string>();
        foreach (var entry in archive.Entries)
        {
            result.Add(entry.FullName.Replace('\\', '/'));
        }

        result.Sort(StringComparer.Ordinal);
        return result;
    }

    /// <summary>Checks the four required package assemblies.</summary>
    /// <param name="entries">The package entries.</param>
    /// <returns>A JSON object keyed by target framework.</returns>
    private static JsonObject CheckFrameworks(List<string> entries)
    {
        var result = new JsonObject();
        foreach (var framework in Frameworks)
        {
            result[framework] = CountEqual(entries, $"lib/{framework}/PresentationCore.dll");
        }

        return result;
    }

    /// <summary>Tests all framework counts.</summary>
    /// <param name="checks">The framework count object.</param>
    /// <returns>True when every required assembly occurs once.</returns>
    private static bool FrameworksPass(JsonObject checks)
    {
        foreach (var framework in Frameworks)
        {
            if (checks[framework]!.GetValue<int>() != 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the unique package nuspec.</summary>
    /// <param name="archive">The package archive.</param>
    /// <returns>The nuspec document.</returns>
    private static XDocument ReadNuspec(ZipArchive archive)
    {
        ZipArchiveEntry? match = null;
        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (match is not null)
            {
                throw new InvalidDataException("Package must contain exactly one nuspec.");
            }

            match = entry;
        }

        if (match is null)
        {
            throw new InvalidDataException("Package must contain exactly one nuspec.");
        }

        using var stream = match.Open();
        return XDocument.Load(stream);
    }

    /// <summary>Reads one required nuspec metadata element.</summary>
    /// <param name="document">The nuspec document.</param>
    /// <param name="name">The local element name.</param>
    /// <returns>The element value.</returns>
    private static string RequiredElement(XDocument document, string name)
    {
        string? result = null;
        foreach (var element in document.Descendants())
        {
            if (element.Name.LocalName != name)
            {
                continue;
            }

            if (result is not null)
            {
                throw new InvalidDataException($"Nuspec contains duplicate {name} elements.");
            }

            result = element.Value;
        }

        return result ?? throw new InvalidDataException($"Nuspec is missing {name}.");
    }

    /// <summary>Finds forbidden package payloads.</summary>
    /// <param name="entries">The package entries.</param>
    /// <returns>The forbidden entries.</returns>
    private static List<string> FindForbiddenEntries(List<string> entries)
    {
        var result = new List<string>();
        foreach (var entry in entries)
        {
            if (entry.Contains("/test", StringComparison.OrdinalIgnoreCase) ||
                entry.StartsWith("validation/", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(entry);
            }
        }

        return result;
    }

    /// <summary>Counts exact case-insensitive entry matches.</summary>
    /// <param name="entries">The candidate entries.</param>
    /// <param name="expected">The expected entry.</param>
    /// <returns>The match count.</returns>
    private static int CountEqual(List<string> entries, string expected)
    {
        var count = 0;
        foreach (var entry in entries)
        {
            if (entry.Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Normalizes an allowed reference root.</summary>
    /// <param name="path">The root path.</param>
    /// <returns>The rooted path with a trailing separator.</returns>
    private static string NormalizeRoot(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
    }

    /// <summary>Reads nonempty resolved reference paths.</summary>
    /// <param name="path">The reference-list path.</param>
    /// <returns>The sorted full paths.</returns>
    private static List<string> ReadReferencePaths(string path)
    {
        var result = new List<string>();
        foreach (var line in File.ReadLines(path))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                result.Add(Path.GetFullPath(line));
            }
        }

        result.Sort(StringComparer.Ordinal);
        return result;
    }

    /// <summary>Finds the selected candidate owner assembly.</summary>
    /// <param name="references">The resolved references.</param>
    /// <returns>The PresentationCore paths.</returns>
    private static List<string> FindPresentationCore(List<string> references)
    {
        var result = new List<string>();
        foreach (var path in references)
        {
            if (Path.GetFileName(path).Equals("PresentationCore.dll", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(path);
            }
        }

        return result;
    }

    /// <summary>Finds official desktop reference/runtime contamination.</summary>
    /// <param name="references">The resolved references.</param>
    /// <returns>The forbidden paths.</returns>
    private static List<string> FindForbiddenReferences(List<string> references)
    {
        var result = new List<string>();
        foreach (var path in references)
        {
            if (path.Contains("microsoft.windowsdesktop.app.ref", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("microsoft.windowsdesktop.app.runtime", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(path);
            }
        }

        return result;
    }

    /// <summary>Tests whether project assets contain the exact candidate library.</summary>
    /// <param name="assetsPath">The project assets path.</param>
    /// <param name="expectedLibrary">The expected library key.</param>
    /// <returns>True when the exact library is present.</returns>
    private static bool AssetsContain(string assetsPath, string expectedLibrary)
    {
        var root = JsonNode.Parse(File.ReadAllText(assetsPath))?.AsObject();
        var libraries = root?["libraries"]?.AsObject()
            ?? throw new InvalidDataException("Assets libraries are missing.");
        return libraries.ContainsKey(expectedLibrary);
    }

    /// <summary>Reads, validates, and sorts a SHA-256 manifest.</summary>
    /// <param name="path">The manifest path.</param>
    /// <returns>Normalized manifest rows.</returns>
    private static List<string> ReadManifest(string path)
    {
        var result = new List<string>();
        foreach (var line in File.ReadLines(path))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                result.Add(ParseManifestRow(line));
            }
        }

        result.Sort(StringComparer.Ordinal);
        RejectDuplicatePaths(result);
        return result;
    }

    /// <summary>Parses one strict manifest row.</summary>
    /// <param name="line">The manifest row.</param>
    /// <returns>A normalized path-tab-hash row.</returns>
    private static string ParseManifestRow(string line)
    {
        var separator = line.IndexOf("  ", StringComparison.Ordinal);
        if (separator != Sha256Length)
        {
            throw new InvalidDataException("Manifest row must be '<sha256>  <relative-path>'.");
        }

        var hash = line[..separator].ToLowerInvariant();
        _ = Convert.FromHexString(hash);
        var path = line[(separator + ManifestSeparatorLength)..].TrimStart('.').TrimStart('/');
        if (path.Length == 0 || Path.IsPathRooted(path) || path.Contains("../", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Manifest path must be a nonempty relative child path.");
        }

        return $"{path}\t{hash}";
    }

    /// <summary>Rejects duplicate manifest paths.</summary>
    /// <param name="rows">The sorted rows.</param>
    private static void RejectDuplicatePaths(List<string> rows)
    {
        string? prior = null;
        foreach (var row in rows)
        {
            var path = RowPath(row);
            if (path == prior)
            {
                throw new InvalidDataException($"Duplicate manifest path: {path}");
            }

            prior = path;
        }
    }

    /// <summary>Hashes and sorts every local-feed package.</summary>
    /// <param name="root">The feed root.</param>
    /// <returns>Normalized manifest rows.</returns>
    private static List<string> ReadFeed(string root)
    {
        var result = new List<string>();
        foreach (var path in Directory.EnumerateFiles(root, "*.nupkg", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            result.Add($"{relative}\t{Hash(path)}");
        }

        result.Sort(StringComparer.Ordinal);
        return result;
    }

    /// <summary>Tests whether a feed contains the candidate package.</summary>
    /// <param name="rows">The normalized feed rows.</param>
    /// <returns>True when the candidate package is present.</returns>
    private static bool ContainsCandidatePackage(List<string> rows)
    {
        foreach (var row in rows)
        {
            var name = Path.GetFileName(RowPath(row));
            if (name.StartsWith("RPF.PresentationCore.", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Extracts the path from a normalized manifest row.</summary>
    /// <param name="row">The normalized row.</param>
    /// <returns>The relative path.</returns>
    private static string RowPath(string row)
    {
        var separator = row.IndexOf('\t');
        return row[..separator];
    }

    /// <summary>Tests two string lists for exact ordered equality.</summary>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <returns>True when every row is equal.</returns>
    private static bool EqualOrdinal(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!left[index].Equals(right[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates a common selector or coverage receipt.</summary>
    /// <param name="command">The command name.</param>
    /// <param name="profile">The selector profile.</param>
    /// <param name="success">The gate result.</param>
    /// <returns>The receipt root.</returns>
    private static JsonObject StartReceipt(string command, string profile, bool success)
    {
        return new JsonObject
        {
            [CommandKey] = command,
            [nameof(profile)] = profile,
            [SuccessKey] = success,
        };
    }

    /// <summary>Writes a receipt to a new path.</summary>
    /// <param name="receiptPath">The receipt path.</param>
    /// <param name="success">The gate result.</param>
    /// <param name="receipt">The receipt content.</param>
    /// <returns>The gate exit code.</returns>
    private static int Finish(string receiptPath, bool success, JsonObject receipt)
    {
        var fullPath = Path.GetFullPath(receiptPath);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(output);
        writer.WriteLine(receipt.ToJsonString(JsonOptions));
        return success ? 0 : 1;
    }

    /// <summary>Calculates a lower-case SHA-256 digest.</summary>
    /// <param name="path">The file to hash.</param>
    /// <returns>The hexadecimal digest.</returns>
    private static string Hash(string path)
    {
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    }

    /// <summary>Reports a rejected command to standard error.</summary>
    /// <param name="exception">The rejection.</param>
    private static void Report(Exception exception)
    {
        using var error = new StreamWriter(Console.OpenStandardError());
        error.WriteLine(exception);
    }
}
