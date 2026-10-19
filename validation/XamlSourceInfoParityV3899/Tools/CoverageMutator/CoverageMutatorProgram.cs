// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace XamlSourceInfoParityV3899.Coverage;

/// <summary>Creates internally coherent, deterministic Cobertura negative controls.</summary>
public static partial class CoverageMutatorProgram
{
    /// <summary>The exit code used for an invalid command invocation.</summary>
    private const int InvalidArgumentsExitCode = 2;

    /// <summary>The Cobertura element name for a reported class.</summary>
    private const string ClassElement = "class";

    /// <summary>The Cobertura attribute containing covered and total branch counts.</summary>
    private const string ConditionCoverageAttribute = "condition-coverage";

    /// <summary>Mutates all classes whose exact Cobertura filename matches the selected source file.</summary>
    /// <param name="args">Positive report, new output, exact filename, and mode.</param>
    /// <returns>Zero on success, or two for invalid command syntax.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 4 || args[3] is not ("zero-hits" or "remove-file"))
        {
            return InvalidArgumentsExitCode;
        }

        var document = XDocument.Load(args[0], LoadOptions.PreserveWhitespace);
        var selected = FindSelectedClasses(document, args[2]);
        if (selected.Count == 0)
        {
            throw new InvalidOperationException($"Selected file {args[2]} has no measured classes.");
        }

        var selectedLines = CollectOwnLines(selected);
        if (selectedLines.Count == 0)
        {
            throw new InvalidOperationException($"Selected file {args[2]} has no measured lines.");
        }

        if (args[3] == "zero-hits")
        {
            ZeroSelectedLines(selected, selectedLines);
        }
        else
        {
            foreach (var type in selected)
            {
                type.Remove();
            }
        }

        Normalize(document);
        using var stream = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        document.Save(stream, SaveOptions.DisableFormatting);
        return 0;
    }

    /// <summary>Finds classes for an exact Cobertura source name.</summary>
    /// <param name="document">The report document.</param>
    /// <param name="filename">The exact source filename.</param>
    /// <returns>All matching class elements.</returns>
    private static List<XElement> FindSelectedClasses(XDocument document, string filename)
    {
        var selected = new List<XElement>();
        foreach (var element in document.Descendants(ClassElement))
        {
            if (string.Equals((string?)element.Attribute(nameof(filename)), filename, StringComparison.Ordinal))
            {
                selected.Add(element);
            }
        }

        return selected;
    }

    /// <summary>Collects class-level lines without duplicated method entries.</summary>
    /// <param name="elements">The elements whose direct lines are selected.</param>
    /// <returns>The collected line elements.</returns>
    private static List<XElement> CollectOwnLines(IEnumerable<XElement> elements)
    {
        var lines = new List<XElement>();
        foreach (var element in elements)
        {
            lines.AddRange(GetOwnLines(element));
        }

        return lines;
    }

    /// <summary>Returns lines owned directly by an element.</summary>
    /// <param name="element">The class or method element.</param>
    /// <returns>The direct line children.</returns>
    private static IEnumerable<XElement> GetOwnLines(XElement element) =>
        element.Element("lines")?.Elements("line") ?? [];

    /// <summary>Clears hits and branches from both class and repeated method entries.</summary>
    /// <param name="selected">The selected class elements.</param>
    /// <param name="selectedLines">The direct class-level line elements.</param>
    private static void ZeroSelectedLines(IEnumerable<XElement> selected, IEnumerable<XElement> selectedLines)
    {
        foreach (var line in selectedLines)
        {
            ZeroLine(line);
        }

        foreach (var type in selected)
        {
            foreach (var method in type.Descendants("method"))
            {
                foreach (var line in GetOwnLines(method))
                {
                    ZeroLine(line);
                }
            }
        }
    }

    /// <summary>Clears a line hit and any branch hits.</summary>
    /// <param name="line">The line to clear.</param>
    private static void ZeroLine(XElement line)
    {
        line.SetAttributeValue("hits", "0");
        ZeroBranches(line);
    }

    /// <summary>Clears coherent branch counts on one line.</summary>
    /// <param name="line">The line whose branch counts are cleared.</param>
    private static void ZeroBranches(XElement line)
    {
        if (!string.Equals((string?)line.Attribute("branch"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var counts = ReadConditionCoverage((string?)line.Attribute(ConditionCoverageAttribute));
        line.SetAttributeValue(
            ConditionCoverageAttribute,
            $"0% (0/{counts.Total.ToString(CultureInfo.InvariantCulture)})");
        foreach (var condition in line.Descendants("condition"))
        {
            condition.SetAttributeValue("coverage", "0%");
        }
    }

    /// <summary>Recomputes all Cobertura aggregate counts and rates.</summary>
    /// <param name="document">The report to normalize.</param>
    private static void Normalize(XDocument document)
    {
        foreach (var method in document.Descendants("method"))
        {
            SetRates(method, GetOwnLines(method));
        }

        foreach (var type in document.Descendants(ClassElement))
        {
            SetRates(type, GetOwnLines(type));
        }

        foreach (var package in document.Descendants("package"))
        {
            var packageClasses = package.Element("classes")?.Elements(ClassElement) ?? [];
            SetRates(package, CollectOwnLines(packageClasses));
        }

        var root = document.Root!;
        var allLines = CollectOwnLines(document.Descendants(ClassElement));
        var totals = Count(allLines);
        root.SetAttributeValue("lines-covered", totals.LineCovered.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeValue("lines-valid", totals.LineTotal.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeValue("branches-covered", totals.BranchCovered.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeValue("branches-valid", totals.BranchTotal.ToString(CultureInfo.InvariantCulture));
        SetRates(root, allLines);
    }

    /// <summary>Writes exact aggregate line and branch rates.</summary>
    /// <param name="element">The element receiving aggregate rates.</param>
    /// <param name="source">The line entries included in the rates.</param>
    private static void SetRates(XElement element, IEnumerable<XElement> source)
    {
        var totals = Count(source);
        element.SetAttributeValue("line-rate", Rate(totals.LineCovered, totals.LineTotal));
        element.SetAttributeValue("branch-rate", Rate(totals.BranchCovered, totals.BranchTotal));
    }

    /// <summary>Counts executable lines and branch conditions.</summary>
    /// <param name="source">The line entries to count.</param>
    /// <returns>Complete line and branch counts.</returns>
    private static Counts Count(IEnumerable<XElement> source)
    {
        var lineCovered = 0;
        var lineTotal = 0;
        var branchCovered = 0;
        var branchTotal = 0;
        foreach (var line in source)
        {
            lineTotal++;
            if (int.Parse(line.Attribute("hits")!.Value, CultureInfo.InvariantCulture) > 0)
            {
                lineCovered++;
            }

            if (string.Equals((string?)line.Attribute("branch"), "true", StringComparison.OrdinalIgnoreCase))
            {
                var counts = ReadConditionCoverage((string?)line.Attribute(ConditionCoverageAttribute));
                branchCovered += counts.Covered;
                branchTotal += counts.Total;
            }
        }

        return new(lineCovered, lineTotal, branchCovered, branchTotal);
    }

    /// <summary>Parses exact covered and total branch counts.</summary>
    /// <param name="value">The Cobertura condition-coverage value.</param>
    /// <returns>The covered and total counts.</returns>
    private static (int Covered, int Total) ReadConditionCoverage(string? value)
    {
        var match = BranchCounts().Match(value ?? string.Empty);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Invalid condition-coverage value: {value ?? "<null>"}");
        }

        return (
            int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
    }

    /// <summary>Formats an invariant exact coverage rate.</summary>
    /// <param name="covered">The covered item count.</param>
    /// <param name="total">The total item count.</param>
    /// <returns>The invariant decimal rate.</returns>
    private static string Rate(int covered, int total) =>
        total == 0 ? "0" : ((decimal)covered / total).ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\((\d+)/(\d+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex BranchCounts();

    /// <summary>Represents complete Cobertura line and branch counts.</summary>
    /// <param name="LineCovered">The covered line count.</param>
    /// <param name="LineTotal">The total line count.</param>
    /// <param name="BranchCovered">The covered branch count.</param>
    /// <param name="BranchTotal">The total branch count.</param>
    private readonly record struct Counts(int LineCovered, int LineTotal, int BranchCovered, int BranchTotal);
}
