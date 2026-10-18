using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: CoverageMutator POSITIVE_XML NEGATIVE_XML");
    return 2;
}

var document = XDocument.Load(args[0], LoadOptions.PreserveWhitespace);
var target = document.Descendants("class").Single(element =>
    (string?)element.Attribute("name") == "System.Windows.Diagnostics.ResourceDictionaryInfo");
var targetLines = target.Element("lines")!.Elements("line").ToArray();
foreach (var line in target.Descendants("line"))
{
    line.SetAttributeValue("hits", "0");
}

foreach (var method in target.Element("methods")!.Elements("method"))
{
    SetLineRate(method, method.Element("lines")!.Elements("line"));
}

SetLineRate(target, targetLines);
foreach (var package in document.Descendants("package"))
{
    SetLineRate(package, package.Element("classes")!.Elements("class").SelectMany(type => type.Element("lines")!.Elements("line")));
}

var root = document.Root!;
var allLines = document.Descendants("class").SelectMany(type => type.Element("lines")!.Elements("line")).ToArray();
var covered = allLines.Count(line => int.Parse((string)line.Attribute("hits")!, CultureInfo.InvariantCulture) > 0);
root.SetAttributeValue("lines-covered", covered.ToString(CultureInfo.InvariantCulture));
root.SetAttributeValue("lines-valid", allLines.Length.ToString(CultureInfo.InvariantCulture));
SetLineRate(root, allLines);
document.Save(args[1], SaveOptions.DisableFormatting);
var cleared = target.Descendants("line").Count();
var targetLineRate = (string)target.Attribute("line-rate")!;
Console.WriteLine($"targetEntriesCleared={cleared}; rootLines={covered}/{allLines.Length}; targetLineRate={targetLineRate}");
return 0;

static void SetLineRate(XElement element, System.Collections.Generic.IEnumerable<XElement> source)
{
    var lines = source.ToArray();
    var covered = lines.Count(line => int.Parse((string)line.Attribute("hits")!, CultureInfo.InvariantCulture) > 0);
    var rate = lines.Length == 0 ? 1m : (decimal)covered / lines.Length;
    element.SetAttributeValue("line-rate", rate.ToString(CultureInfo.InvariantCulture));
}
