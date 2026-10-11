// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Printing;

namespace System.Windows.Controls;

/// <summary>Builds the settings the properties page of the print dialog offers from what a printer reports it supports.</summary>
internal static class PrintDialogProperties
{
    /// <summary>The name of the paper size setting.</summary>
    internal const string PaperSize = "PaperSize";

    /// <summary>The name of the orientation setting.</summary>
    internal const string Orientation = "Orientation";

    /// <summary>The name of the two-sided printing setting.</summary>
    internal const string TwoSided = "TwoSided";

    /// <summary>The name of the color setting.</summary>
    internal const string Color = "Color";

    /// <summary>The name of the print quality setting.</summary>
    internal const string Quality = "Quality";

    /// <summary>The name of the pages per sheet setting.</summary>
    internal const string PagesPerSheet = "PagesPerSheet";

    /// <summary>The difference in device-independent units below which two paper sizes are the same size.</summary>
    private const double SizeTolerance = 0.01;

    /// <summary>Creates the settings for a printer.</summary>
    /// <param name="capabilities">What the printer supports.</param>
    /// <param name="ticket">The print ticket whose settings are shown as chosen.</param>
    /// <returns>The settings the printer offers more than one option for, in the order the page shows them.</returns>
    internal static List<PrintDialogFeature> Create(PrintCapabilities capabilities, PrintTicket ticket)
    {
        List<PrintDialogFeature> features = [];
        AddSizes(features, capabilities.PageMediaSizeCapability, ticket.PageMediaSize);
        AddEnum(features, PageOrientations(capabilities), ticket.PageOrientation, Orientation, "Orientation", static (target, value) => target.PageOrientation = value);
        AddEnum(features, capabilities.DuplexingCapability, ticket.Duplexing, TwoSided, "Two-sided printing", static (target, value) => target.Duplexing = value);
        AddEnum(features, capabilities.OutputColorCapability, ticket.OutputColor, Color, "Color", static (target, value) => target.OutputColor = value);
        AddEnum(features, capabilities.OutputQualityCapability, ticket.OutputQuality, Quality, "Print quality", static (target, value) => target.OutputQuality = value);
        AddPagesPerSheet(features, capabilities.PagesPerSheetCapability, ticket.PagesPerSheet);
        return features;
    }

    /// <summary>Writes the chosen option of every setting into a print ticket.</summary>
    /// <param name="features">The settings.</param>
    /// <param name="ticket">The print ticket.</param>
    internal static void Apply(List<PrintDialogFeature> features, PrintTicket ticket)
    {
        for (var index = 0; index < features.Count; index++)
        {
            features[index].Apply(ticket);
        }
    }

    /// <summary>Gets the orientations a printer supports, without the reverse ones a page setting does not offer.</summary>
    /// <param name="capabilities">What the printer supports.</param>
    /// <returns>The orientations.</returns>
    private static List<PageOrientation> PageOrientations(PrintCapabilities capabilities)
    {
        List<PageOrientation> orientations = [with(capabilities.PageOrientationCapability.Count)];
        foreach (var orientation in capabilities.PageOrientationCapability)
        {
            if (orientation is PageOrientation.Portrait or PageOrientation.Landscape)
            {
                orientations.Add(orientation);
            }
        }

        return orientations;
    }

    /// <summary>Adds the paper size setting.</summary>
    /// <param name="features">The settings.</param>
    /// <param name="sizes">The sizes the printer supports.</param>
    /// <param name="current">The size of the print ticket; may be null.</param>
    private static void AddSizes(List<PrintDialogFeature> features, ReadOnlyCollection<PageMediaSize> sizes, PageMediaSize? current)
    {
        if (sizes.Count < 2)
        {
            return;
        }

        var labels = new string[sizes.Count];
        var selected = -1;
        for (var index = 0; index < sizes.Count; index++)
        {
            labels[index] = DescribeSize(sizes[index]);
            if (current is not null && SameSize(sizes[index], current))
            {
                selected = index;
            }
        }

        features.Add(new(PaperSize, "Paper size", labels, selected, (target, index) => target.PageMediaSize = sizes[index]));
    }

    /// <summary>Adds the pages per sheet setting.</summary>
    /// <param name="features">The settings.</param>
    /// <param name="counts">The counts the printer supports.</param>
    /// <param name="current">The count of the print ticket; may be null.</param>
    private static void AddPagesPerSheet(List<PrintDialogFeature> features, ReadOnlyCollection<int> counts, int? current)
    {
        if (counts.Count < 2)
        {
            return;
        }

        var labels = new string[counts.Count];
        var selected = -1;
        for (var index = 0; index < counts.Count; index++)
        {
            labels[index] = counts[index].ToString(CultureInfo.CurrentCulture);
            if (counts[index] == current)
            {
                selected = index;
            }
        }

        features.Add(new(PagesPerSheet, "Pages per sheet", labels, selected, (target, index) => target.PagesPerSheet = counts[index]));
    }

    /// <summary>Adds a setting whose options are the values of an enumeration.</summary>
    /// <typeparam name="T">The enumeration.</typeparam>
    /// <param name="features">The settings.</param>
    /// <param name="options">The options the printer supports.</param>
    /// <param name="current">The value of the print ticket; may be null.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="title">The text shown for the setting.</param>
    /// <param name="apply">Writes a value into a print ticket.</param>
    private static void AddEnum<T>(List<PrintDialogFeature> features, IReadOnlyList<T> options, T? current, string name, string title, Action<PrintTicket, T> apply)
        where T : struct, Enum
    {
        if (options.Count < 2)
        {
            return;
        }

        var labels = new string[options.Count];
        var selected = -1;
        for (var index = 0; index < options.Count; index++)
        {
            labels[index] = Humanize(options[index].ToString());
            if (current is { } value && EqualityComparer<T>.Default.Equals(options[index], value))
            {
                selected = index;
            }
        }

        features.Add(new(name, title, labels, selected, (target, index) => apply(target, options[index])));
    }

    /// <summary>Tells whether two media sizes are the same.</summary>
    /// <param name="left">The first size.</param>
    /// <param name="right">The second size.</param>
    /// <returns>True when both have the same name, or neither has one and the dimensions are the same.</returns>
    private static bool SameSize(PageMediaSize left, PageMediaSize right) =>
        left.PageMediaSizeName is not null || right.PageMediaSizeName is not null
            ? left.PageMediaSizeName == right.PageMediaSizeName
            : Math.Abs((left.Width ?? 0) - (right.Width ?? 0)) < SizeTolerance && Math.Abs((left.Height ?? 0) - (right.Height ?? 0)) < SizeTolerance;

    /// <summary>Describes a media size.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The name of the size, else its dimensions in device-independent units.</returns>
    private static string DescribeSize(PageMediaSize size) => size.PageMediaSizeName is { } name
        ? Humanize(name.ToString())
        : string.Create(CultureInfo.CurrentCulture, $"{size.Width:0.#} x {size.Height:0.#}");

    /// <summary>Puts a space before each capital letter that follows a lower-case letter or a digit, as in <c>TwoSidedLongEdge</c>.</summary>
    /// <param name="name">The name of an enumeration value.</param>
    /// <returns>The text.</returns>
    private static string Humanize(string name)
    {
        var extra = 0;
        for (var index = 1; index < name.Length; index++)
        {
            extra += StartsWord(name, index) ? 1 : 0;
        }

        return extra == 0 ? name : string.Create(name.Length + extra, name, static (target, source) => SpreadWords(source, target));
    }

    /// <summary>Copies a name and puts a space where a word starts.</summary>
    /// <param name="source">The name.</param>
    /// <param name="target">The buffer that receives the text.</param>
    private static void SpreadWords(string source, Span<char> target)
    {
        var position = 0;
        for (var index = 0; index < source.Length; index++)
        {
            if (index > 0 && StartsWord(source, index))
            {
                target[position] = ' ';
                position++;
            }

            target[position] = source[index];
            position++;
        }
    }

    /// <summary>Tells whether a word starts at a character of a name.</summary>
    /// <param name="name">The name.</param>
    /// <param name="index">The index of the character, which is not the first.</param>
    /// <returns>True for a capital letter after a lower-case letter or a digit.</returns>
    private static bool StartsWord(string name, int index) => char.IsUpper(name[index]) && (char.IsLower(name[index - 1]) || char.IsDigit(name[index - 1]));
}
