using System.Globalization;
using System.Xml.Linq;

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: CoverageMutator POSITIVE_XML NEGATIVE_XML TYPE_NAME");
    return 2;
}

var document = XDocument.Load(args[0], LoadOptions.PreserveWhitespace);
var targets = document.Descendants("class")
    .Where(element => (string?)element.Attribute("name") == args[2])
    .ToArray();
if (targets.Length != 1)
{
    Console.Error.WriteLine($"Expected one class named {args[2]}, found {targets.Length}.");
    return 3;
}

var target = targets[0];
foreach (var line in target.Descendants("line"))
{
    line.SetAttributeValue("hits", "0");
    if (string.Equals((string?)line.Attribute("branch"), "True", StringComparison.OrdinalIgnoreCase))
    {
        var (_, total) = ReadBranchCoverage(line);
        line.SetAttributeValue("condition-coverage", $"0% (0/{total})");
    }
}

foreach (var method in target.Element("methods")?.Elements("method") ?? [])
{
    SetRates(method, method.Element("lines")?.Elements("line") ?? []);
}

SetRates(target, target.Element("lines")?.Elements("line") ?? []);
foreach (var package in document.Descendants("package"))
{
    SetRates(package, package.Element("classes")?.Elements("class")
        .SelectMany(type => type.Element("lines")?.Elements("line") ?? []) ?? []);
}

var allLines = document.Descendants("class")
    .SelectMany(type => type.Element("lines")?.Elements("line") ?? [])
    .ToArray();
var root = document.Root!;
var coveredLines = allLines.Count(IsCovered);
var branchTotals = allLines.Select(ReadBranchCoverage).Aggregate(
    (Covered: 0, Total: 0),
    (sum, value) => (sum.Covered + value.Covered, sum.Total + value.Total));
root.SetAttributeValue("lines-covered", coveredLines.ToString(CultureInfo.InvariantCulture));
root.SetAttributeValue("lines-valid", allLines.Length.ToString(CultureInfo.InvariantCulture));
root.SetAttributeValue("branches-covered", branchTotals.Covered.ToString(CultureInfo.InvariantCulture));
root.SetAttributeValue("branches-valid", branchTotals.Total.ToString(CultureInfo.InvariantCulture));
SetRates(root, allLines);

document.Save(args[1], SaveOptions.DisableFormatting);
var targetLines = target.Element("lines")!.Elements("line").ToArray();
var targetBranches = targetLines.Select(ReadBranchCoverage).Aggregate(
    (Covered: 0, Total: 0),
    (sum, value) => (sum.Covered + value.Covered, sum.Total + value.Total));
Console.WriteLine(
    $"type={args[2]}; duplicatedEntriesCleared={target.Descendants("line").Count()}; " +
    $"targetLines=0/{targetLines.Length}; targetBranches={targetBranches.Covered}/{targetBranches.Total}; " +
    $"rootLines={coveredLines}/{allLines.Length}; rootBranches={branchTotals.Covered}/{branchTotals.Total}");
return 0;

static bool IsCovered(XElement line) =>
    int.Parse((string)line.Attribute("hits")!, CultureInfo.InvariantCulture) > 0;

static (int Covered, int Total) ReadBranchCoverage(XElement line)
{
    var value = (string?)line.Attribute("condition-coverage");
    if (string.IsNullOrEmpty(value))
    {
        return (0, 0);
    }

    var open = value.IndexOf('(', StringComparison.Ordinal);
    var slash = value.IndexOf('/', open + 1);
    var close = value.IndexOf(')', slash + 1);
    return (
        int.Parse(value.AsSpan(open + 1, slash - open - 1), CultureInfo.InvariantCulture),
        int.Parse(value.AsSpan(slash + 1, close - slash - 1), CultureInfo.InvariantCulture));
}

static void SetRates(XElement element, IEnumerable<XElement> source)
{
    var lines = source.ToArray();
    var coveredLines = lines.Count(IsCovered);
    var branches = lines.Select(ReadBranchCoverage).Aggregate(
        (Covered: 0, Total: 0),
        (sum, value) => (sum.Covered + value.Covered, sum.Total + value.Total));
    var lineRate = lines.Length == 0 ? 1m : (decimal)coveredLines / lines.Length;
    var branchRate = branches.Total == 0 ? 1m : (decimal)branches.Covered / branches.Total;
    element.SetAttributeValue("line-rate", lineRate.ToString(CultureInfo.InvariantCulture));
    element.SetAttributeValue("branch-rate", branchRate.ToString(CultureInfo.InvariantCulture));
}
