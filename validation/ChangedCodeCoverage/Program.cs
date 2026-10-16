using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ChangedCodeCoverage;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            string? report = null, manifest = null, receipt = null;
            var root = Environment.CurrentDirectory;
            var files = new List<string>();
            for (var i = 0; i < args.Length; i++)
            {
                if (i + 1 == args.Length) throw new InvalidDataException("Each option needs a value.");
                var value = args[++i];
                switch (args[i - 1])
                {
                    case "--report": report = value; break;
                    case "--manifest": manifest = value; break;
                    case "--receipt": receipt = value; break;
                    case "--source-root": root = value; break;
                    case "--file": files.Add(value); break;
                    default: throw new InvalidDataException($"Unknown option: {args[i - 1]}");
                }
            }

            if (report is null || receipt is null || (manifest is null) == (files.Count == 0))
                throw new InvalidDataException("Usage: --report cobertura.xml --receipt receipt.json [--source-root directory] (--file path [--file path ...] | --manifest changed-lines.json)");

            var selection = manifest is null
                ? new Selection(files.Select(path => new SelectedFile(path, null)).ToArray())
                : JsonSerializer.Deserialize<Selection>(File.ReadAllText(manifest), CoverageGate.JsonOptions)
                    ?? throw new InvalidDataException("Empty manifest.");
            var result = CoverageGate.Evaluate(report, root, selection);
            var receiptPath = Path.GetFullPath(receipt);
            Directory.CreateDirectory(Path.GetDirectoryName(receiptPath)!);
            File.WriteAllText(receiptPath, JsonSerializer.Serialize(result, CoverageGate.JsonOptions) + Environment.NewLine);
            Console.WriteLine($"Lines: {result.Lines.Covered}/{result.Lines.Total}; branches: {result.Branches.Covered}/{result.Branches.Total}; minimum: {result.MinimumPercent}%; {(result.Passed ? "PASS" : "FAIL")}");
            Console.WriteLine(receiptPath);
            return result.Passed ? 0 : 1;
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or XmlException or JsonException or ArgumentException or InvalidOperationException)
        {
            Console.Error.WriteLine(error.Message);
            return 2;
        }
    }
}

public sealed record LineRange(int Start, int End);
public sealed record SelectedFile(string Path, LineRange[]? Ranges);
public sealed record Selection(SelectedFile[] Files);
public sealed record Metric(int Covered, int Total)
{
    public decimal? Percent => Total == 0 ? null : 100m * Covered / Total;
    public bool Meets(decimal minimum) => Total == 0 || 100m * Covered >= minimum * Total;
}
public sealed record LineReceipt(int Number, bool Covered, int CoveredBranches, int TotalBranches);
public sealed record FileReceipt(string Path, string SourceSha256, LineRange[]? Ranges, LineReceipt[] ExecutableLines);
public sealed record CoverageReceipt(string ReportPath, string ReportSha256, string Scope, decimal MinimumPercent,
    Metric Lines, Metric Branches, bool Passed, FileReceipt[] Files);

public static partial class CoverageGate
{
    public static JsonSerializerOptions JsonOptions => new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true, WriteIndented = true };
    public const decimal MinimumPercent = 98m;

    public static CoverageReceipt Evaluate(string reportPath, string sourceRoot, Selection selection)
    {
        var root = Path.GetFullPath(sourceRoot);
        if (selection.Files is null || selection.Files.Length == 0) throw new InvalidDataException("Select at least one source file.");
        var requested = new Dictionary<string, SelectedFile>(StringComparer.Ordinal);
        foreach (var file in selection.Files)
        {
            var path = Path.GetFullPath(file.Path, root);
            if (!File.Exists(path)) throw new InvalidDataException($"Selected source does not exist: {path}");
            if (!requested.TryAdd(path, file)) throw new InvalidDataException($"Duplicate selected source: {path}");
            if (file.Ranges is { Length: 0 } || file.Ranges?.Any(range => range.Start < 1 || range.End < range.Start) == true)
                throw new InvalidDataException($"Invalid line ranges: {path}");
            if (file.Ranges?.Any(range => range.End > File.ReadLines(path).Count()) == true)
                throw new InvalidDataException($"Line range exceeds source length: {path}");
        }

        using var reader = XmlReader.Create(reportPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var document = XDocument.Load(reader);
        if (document.Root?.Name != "coverage") throw new InvalidDataException("Expected a Cobertura coverage document.");
        var sources = document.Root.Element("sources")?.Elements("source").Select(source => source.Value).Where(Path.IsPathFullyQualified).ToArray() ?? [];
        var measured = new Dictionary<string, SortedDictionary<int, LineReceipt>>(StringComparer.Ordinal);
        var classes = new HashSet<(string Path, string Name)>();
        foreach (var type in document.Descendants("class"))
        {
            var name = Required(type, "filename").Replace('\\', '/');
            var candidates = Path.IsPathFullyQualified(name)
                ? new[] { Path.GetFullPath(name) }
                : sources.Select(source => Path.GetFullPath(name, source)).Append(Path.GetFullPath(name, root)).Distinct(StringComparer.Ordinal).ToArray();
            var matches = candidates.Where(requested.ContainsKey).ToArray();
            if (matches.Length > 1) throw new InvalidDataException($"Ambiguous source path: {name}");
            if (matches.Length == 0) continue;
            var path = matches[0];
            if (!classes.Add((path, Required(type, "name")))) throw new InvalidDataException($"Duplicate class in coverage report: {path}");
            if (!measured.TryGetValue(path, out var lines)) measured.Add(path, lines = []);
            var classLines = new HashSet<int>();
            foreach (var line in type.Element("lines")?.Elements("line") ?? [])
            {
                var number = NonNegative(Required(line, "number"));
                if (number == 0 || !classLines.Add(number)) throw new InvalidDataException($"Invalid or duplicate line: {path}:{number}");
                var hits = NonNegative(Required(line, "hits"));
                var coveredBranches = 0;
                var totalBranches = 0;
                var branchText = (string?)line.Attribute("branch");
                if (branchText is not null && !bool.TryParse(branchText, out _)) throw new InvalidDataException($"Invalid branch flag: {path}:{number}");
                if (bool.TryParse(branchText, out var hasBranches) && hasBranches)
                {
                    var condition = BranchCounts().Match(Required(line, "condition-coverage"));
                    if (!condition.Success) throw new InvalidDataException($"Unusable branch counts: {path}:{number}");
                    coveredBranches = NonNegative(condition.Groups[1].Value);
                    totalBranches = NonNegative(condition.Groups[2].Value);
                    if (totalBranches == 0 || coveredBranches > totalBranches) throw new InvalidDataException($"Invalid branch counts: {path}:{number}");
                }
                else if (line.Attribute("condition-coverage") is not null) throw new InvalidDataException($"Branch counts without a true branch flag: {path}:{number}");

                // Class-level lines avoid counting the same sequence points again under methods.
                // Distinct generated/nested classes may have different branches on one source line.
                if (lines.TryGetValue(number, out var previous))
                    lines[number] = new(number, previous.Covered || hits > 0, checked(previous.CoveredBranches + coveredBranches), checked(previous.TotalBranches + totalBranches));
                else lines.Add(number, new(number, hits > 0, coveredBranches, totalBranches));
            }
        }

        var receipts = requested.Select(pair =>
        {
            if (!measured.TryGetValue(pair.Key, out var allLines)) throw new InvalidDataException($"Selected source is absent from coverage report: {pair.Key}");
            var selectedLines = allLines.Values.Where(line => pair.Value.Ranges is null || pair.Value.Ranges.Any(range => line.Number >= range.Start && line.Number <= range.End)).ToArray();
            return new FileReceipt(pair.Key, Sha256(pair.Key), pair.Value.Ranges, selectedLines);
        }).ToArray();
        var executable = receipts.SelectMany(file => file.ExecutableLines).ToArray();
        if (executable.Length == 0) throw new InvalidDataException("The selected scope contains no reported executable lines.");
        var lineMetric = new Metric(executable.Count(line => line.Covered), executable.Length);
        var branchMetric = new Metric(executable.Sum(line => line.CoveredBranches), executable.Sum(line => line.TotalBranches));
        return new(Path.GetFullPath(reportPath), Sha256(reportPath), "Reported executable source lines and branches on those lines; whole selected files unless ranges are supplied. Non-executable changed lines do not enter either denominator.", MinimumPercent,
            lineMetric, branchMetric, lineMetric.Meets(MinimumPercent) && branchMetric.Meets(MinimumPercent), receipts);
    }

    private static string Required(XElement element, string name) => (string?)element.Attribute(name) ?? throw new InvalidDataException($"Missing {name} on {element.Name}.");
    [GeneratedRegex(@"^\s*[\d.]+%\s*\((\d+)/(\d+)\)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex BranchCounts();
    private static int NonNegative(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 0 ? number : throw new InvalidDataException($"Invalid nonnegative count: {value}");
    private static string Sha256(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}
