// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace BitmapMetadataBlob.CoverageMutation;

/// <summary>Creates deterministic low-coverage and missing-class Cobertura controls.</summary>
[SuppressMessage("Performance", "PSH1100", Justification = "This one-shot XML mutator favors reviewable selection logic.")]
[SuppressMessage("StyleSharp", "SST1449", Justification = "The command-line mutator emits its retained receipt to standard output.")]
[SuppressMessage("StyleSharp", "SST1442", Justification = "The bounded command-line flow keeps all mutation decisions in one reviewable method.")]
[SuppressMessage("StyleSharp", "SST1443", Justification = "The bounded command-line flow keeps all mutation decisions in one reviewable method.")]
[SuppressMessage("StyleSharp", "SST1523", Justification = "The bounded command-line flow keeps all mutation decisions in one reviewable method.")]
[SuppressMessage("Documentation", "SST1600", Justification = "The private parser is described by the Cobertura mutation contract.")]
public static class Program
{
    /// <summary>The invalid command-line usage exit.</summary>
    private const int UsageErrorExitCode = 2;

    /// <summary>Runs the Cobertura mutator.</summary>
    /// <param name="args">Input report, output report, source suffix, and mutation mode.</param>
    /// <returns>Zero on success or two for invalid command-line usage.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 4)
        {
            Console.Error.WriteLine("Usage: CoverageMutator POSITIVE_XML NEGATIVE_XML SOURCE_SUFFIX zero-hits|remove-classes");
            return UsageErrorExitCode;
        }

        using var reader = XmlReader.Create(args[0], new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        var normalizedSuffix = args[2].Replace('\\', '/');
        var targets = new List<XElement>();
        foreach (var element in document.Descendants("class"))
        {
            var filename = (string?)element.Attribute("filename");
            if (filename?.Replace('\\', '/').EndsWith(normalizedSuffix, StringComparison.Ordinal) == true)
            {
                targets.Add(element);
            }
        }

        if (targets.Count == 0)
        {
            throw new InvalidOperationException($"No class matched source suffix: {normalizedSuffix}");
        }

        var selectedLines = new List<XElement>();
        foreach (var target in targets)
        {
            var lines = target.Element("lines");
            if (lines is not null)
            {
                selectedLines.AddRange(lines.Elements("line"));
            }
        }

        if (selectedLines.Count == 0)
        {
            throw new InvalidOperationException($"Matched source has no measured lines: {normalizedSuffix}");
        }

        if (string.Equals(args[3], "zero-hits", StringComparison.Ordinal))
        {
            foreach (var line in selectedLines)
            {
                line.SetAttributeValue("hits", "0");
                if (bool.TryParse((string?)line.Attribute("branch"), out var hasBranches) && hasBranches)
                {
                    var total = BranchTotal((string?)line.Attribute("condition-coverage"));
                    line.SetAttributeValue("condition-coverage", $"0% (0/{total.ToString(CultureInfo.InvariantCulture)})");
                }
            }
        }
        else if (string.Equals(args[3], "remove-classes", StringComparison.Ordinal))
        {
            foreach (var target in targets)
            {
                target.Remove();
            }
        }
        else
        {
            throw new ArgumentException($"Unknown mode: {args[3]}", nameof(args));
        }

        document.Save(args[1], SaveOptions.DisableFormatting);
        Console.WriteLine($"source={normalizedSuffix}; mode={args[3]}; classes={targets.Count}; lines={selectedLines.Count}; output={Path.GetFullPath(args[1])}");
        return 0;
    }

    private static int BranchTotal(string? value)
    {
        var slash = value?.IndexOf('/', StringComparison.Ordinal) ?? -1;
        var close = value?.IndexOf(')', StringComparison.Ordinal) ?? -1;
        if (slash < 0 || close <= slash)
        {
            throw new InvalidDataException($"Invalid condition-coverage: {value}");
        }

        if (!int.TryParse(value!.AsSpan(slash + 1, close - slash - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var total) || total <= 0)
        {
            throw new InvalidDataException($"Invalid condition-coverage: {value}");
        }

        return total;
    }
}
