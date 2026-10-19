using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

if (args.Length != 4)
{
    Console.Error.WriteLine("Usage: CoverageNegative INPUT.xml OUTPUT.xml RECEIPT.json SOURCE-SUFFIX");
    return 2;
}

var input = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
var receipt = Path.GetFullPath(args[2]);
var suffix = args[3].Replace('\\', '/');
if (!File.Exists(input) || File.Exists(output) || File.Exists(receipt) || !suffix.StartsWith("src/", StringComparison.Ordinal))
{
    Console.Error.WriteLine("Input must exist; fresh output/receipt paths and a repository-relative src/ suffix are required.");
    return 2;
}

using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
var root = document.Root;
if (root?.Name != "coverage")
{
    Console.Error.WriteLine("Expected a Cobertura coverage document.");
    return 2;
}

var selected = document.Descendants("class")
    .Where(element => ((string?)element.Attribute("filename"))?.Replace('\\', '/').EndsWith(suffix, StringComparison.Ordinal) == true)
    .ToArray();
if (selected.Length == 0)
{
    Console.Error.WriteLine("The selected source is absent from the report.");
    return 2;
}

var changedLines = 0;
var changedBranches = 0;
foreach (var type in selected)
{
    foreach (var line in type.Descendants("line"))
    {
        var hits = line.Attribute("hits") ?? throw new InvalidDataException("A selected line has no hits attribute.");
        if (hits.Value != "0")
        {
            hits.Value = "0";
            changedLines++;
        }

        if (bool.TryParse((string?)line.Attribute("branch"), out var hasBranch) && hasBranch)
        {
            var condition = line.Attribute("condition-coverage") ?? throw new InvalidDataException("A branch line has no condition-coverage attribute.");
            var match = Regex.Match(condition.Value, @"^\s*[\d.]+%\s*\(\d+/(\d+)\)\s*$", RegexOptions.CultureInvariant);
            if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var total) || total <= 0)
            {
                throw new InvalidDataException("A selected branch count is unusable.");
            }

            condition.Value = $"0% (0/{total})";
            changedBranches += total;
        }
    }

    UpdateRates(type, type.Element("lines")?.Elements("line") ?? []);
    foreach (var method in type.Descendants("method"))
    {
        UpdateRates(method, method.Element("lines")?.Elements("line") ?? []);
    }
}

foreach (var package in document.Descendants("package"))
{
    UpdateRates(package, package.Descendants("class").SelectMany(type => type.Element("lines")?.Elements("line") ?? []));
}

var allClassLines = document.Descendants("class").SelectMany(type => type.Element("lines")?.Elements("line") ?? []).ToArray();
UpdateRates(root, allClassLines);
var (coveredLines, totalLines, coveredBranches, totalBranches) = Counts(allClassLines);
root.SetAttributeValue("lines-covered", coveredLines);
root.SetAttributeValue("lines-valid", totalLines);
root.SetAttributeValue("branches-covered", coveredBranches);
root.SetAttributeValue("branches-valid", totalBranches);

if (changedLines == 0 || changedBranches == 0)
{
    Console.Error.WriteLine("The negative must clear at least one covered line and one branch.");
    return 2;
}

Directory.CreateDirectory(Path.GetDirectoryName(output)!);
document.Save(output, SaveOptions.DisableFormatting);
var result = new
{
    input = new { path = input, sha256 = Hash(input) },
    output = new { path = output, sha256 = Hash(output) },
    selectedSourceSuffix = suffix,
    selectedClasses = selected.Select(type => (string?)type.Attribute("name")).ToArray(),
    changedCoveredLines = changedLines,
    changedCoveredBranches = changedBranches,
    mutation = "Only Cobertura execution counts/rates for the selected source were cleared; source, DLL, PDB, tests, and the positive report remain unchanged.",
};
Directory.CreateDirectory(Path.GetDirectoryName(receipt)!);
File.WriteAllText(receipt, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
Console.WriteLine(JsonSerializer.Serialize(result));
return 0;

static void UpdateRates(XElement owner, IEnumerable<XElement> lines)
{
    var values = lines.ToArray();
    var (coveredLines, totalLines, coveredBranches, totalBranches) = Counts(values);
    owner.SetAttributeValue("line-rate", Rate(coveredLines, totalLines));
    owner.SetAttributeValue("branch-rate", Rate(coveredBranches, totalBranches));
}

static (int CoveredLines, int TotalLines, int CoveredBranches, int TotalBranches) Counts(IEnumerable<XElement> lines)
{
    var coveredLines = 0;
    var totalLines = 0;
    var coveredBranches = 0;
    var totalBranches = 0;
    foreach (var line in lines)
    {
        totalLines++;
        if (int.TryParse((string?)line.Attribute("hits"), NumberStyles.None, CultureInfo.InvariantCulture, out var hits) && hits > 0)
        {
            coveredLines++;
        }

        if (bool.TryParse((string?)line.Attribute("branch"), out var hasBranch) && hasBranch)
        {
            var match = Regex.Match((string?)line.Attribute("condition-coverage") ?? string.Empty, @"^\s*[\d.]+%\s*\((\d+)/(\d+)\)\s*$", RegexOptions.CultureInvariant);
            if (!match.Success)
            {
                throw new InvalidDataException("A branch count is unusable.");
            }

            coveredBranches += int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            totalBranches += int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        }
    }

    return (coveredLines, totalLines, coveredBranches, totalBranches);
}

static string Rate(int covered, int total) => total == 0 ? "0" : ((decimal)covered / total).ToString("0.################", CultureInfo.InvariantCulture);
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
