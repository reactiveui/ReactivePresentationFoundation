// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Printing.Spooling.Schema;

namespace System.Printing.Spooling.Ipp;

/// <summary>Reads what a printer can do from the attributes it reports over IPP.</summary>
internal static class IppDeviceReader
{
    /// <summary>The number of copies assumed for a printer that does not state how many it prints.</summary>
    private const int FallbackMaxCopies = 9999;

    /// <summary>The factor from hundredths of a millimeter, the unit of IPP sizes, to microns.</summary>
    private const int MicronsPerUnit = 10;

    /// <summary>The suffix of the attributes that list what a printer supports.</summary>
    private const string Supported = "-supported";

    /// <summary>The suffix of the attributes that hold the defaults of a printer.</summary>
    private const string Default = "-default";

    /// <summary>Describes a printer from its attributes. The default of each feature comes first.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The description.</returns>
    internal static PrintDeviceDescription Read(IppGroup printer)
    {
        List<PrintDeviceFeature> features = [];
        AddFeature(features, PrintSchemaNames.PageMediaSize, ReadMedia(printer));
        AddFeature(features, PrintSchemaNames.PageOrientation, ReadNamed(printer, "orientation-requested", static value => IppKeywords.ToOrientation(value)?.ToString()));
        AddFeature(features, "PageOutputColor", ReadNamed(printer, "print-color-mode", static value => IppKeywords.ToOutputColor(value)?.ToString()));
        AddFeature(features, "PageOutputQuality", ReadNamed(printer, "print-quality", static value => IppKeywords.ToQuality(value)?.ToString()));
        AddFeature(features, nameof(PageResolution), ReadResolutions(printer));
        AddFeature(features, "DocumentCollate", ReadNamed(printer, "multiple-document-handling", static value => IppKeywords.ToCollation(value)?.ToString()));
        AddFeature(features, "JobDuplexAllDocumentsContiguously", ReadNamed(printer, "sides", static value => IppKeywords.ToDuplexing(value)?.ToString()));
        AddFeature(features, "JobNUpAllDocumentsContiguously", ReadPagesPerSheet(printer));
        var copies = printer.Find($"copies{Supported}")?.Values is [(int, int High), ..] ? High : FallbackMaxCopies;
        return new(features, copies, (Margin(printer, "left"), Margin(printer, "top"), Margin(printer, "right"), Margin(printer, "bottom")));
    }

    /// <summary>Adds a feature when the printer offers at least one option the print system knows.</summary>
    /// <param name="features">The features.</param>
    /// <param name="name">The name of the feature.</param>
    /// <param name="options">The options.</param>
    private static void AddFeature(List<PrintDeviceFeature> features, string name, List<PrintDeviceOption> options)
    {
        if (options.Count == 0)
        {
            return;
        }

        features.Add(new(name, options));
    }

    /// <summary>Lists the values of an attribute a printer supports, the default first.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <param name="name">The name of the attribute, without its suffix.</param>
    /// <returns>The values.</returns>
    private static List<object> DefaultFirst(IppGroup printer, string name)
    {
        List<object> values = [.. printer.Find(name + Supported)?.Values ?? []];
        if (printer.Find(name + Default)?.Values is [{ } standard, ..] && values.IndexOf(standard) is var index and > 0)
        {
            values.RemoveAt(index);
            values.Insert(0, standard);
        }

        return values;
    }

    /// <summary>Reads a feature whose options their names identify.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <param name="name">The name of the IPP attribute, without its suffix.</param>
    /// <param name="translate">Translates an IPP value to the name of the option; null for a value the print system does not know.</param>
    /// <returns>The options, without duplicates.</returns>
    private static List<PrintDeviceOption> ReadNamed(IppGroup printer, string name, Func<object, string?> translate)
    {
        List<PrintDeviceOption> options = [];
        foreach (var value in DefaultFirst(printer, name))
        {
            if (translate(value) is { } option && !options.Exists(known => string.Equals(known.Name, option, StringComparison.Ordinal)))
            {
                options.Add(new(option));
            }
        }

        return options;
    }

    /// <summary>Reads the media sizes a printer supports.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The media sizes the print system knows.</returns>
    private static List<PrintDeviceOption> ReadMedia(IppGroup printer)
    {
        List<PrintDeviceOption> options = [];
        foreach (var value in DefaultFirst(printer, "media"))
        {
            if (!PwgMedia.TryFind(value as string, out var size))
            {
                continue;
            }

            options.Add(new(
                size.Name.ToString(),
                [
                    new(PrintSchemaNames.MediaSizeWidth, PrintSchemaNames.IntegerType, size.Width.ToString(CultureInfo.InvariantCulture)),
                    new(PrintSchemaNames.MediaSizeHeight, PrintSchemaNames.IntegerType, size.Height.ToString(CultureInfo.InvariantCulture)),
                ]));
        }

        return options;
    }

    /// <summary>Reads the resolutions a printer supports.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The resolutions, in dots per inch.</returns>
    private static List<PrintDeviceOption> ReadResolutions(IppGroup printer)
    {
        List<PrintDeviceOption> options = [];
        foreach (var value in DefaultFirst(printer, "printer-resolution"))
        {
            if (value is (int x, int y, int))
            {
                options.Add(new(null, [Number("ResolutionX", x), Number("ResolutionY", y)]));
            }
        }

        return options;
    }

    /// <summary>Reads the pages-per-sheet counts a printer supports.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The counts.</returns>
    private static List<PrintDeviceOption> ReadPagesPerSheet(IppGroup printer)
    {
        List<PrintDeviceOption> options = [];
        foreach (var value in DefaultFirst(printer, "number-up"))
        {
            if (value is int count)
            {
                options.Add(new(null, [Number("PagesPerSheet", count)]));
            }
        }

        return options;
    }

    /// <summary>Creates a whole number property of an option.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The number.</param>
    /// <returns>The property.</returns>
    private static PrintDeviceScoredProperty Number(string name, int value) => new(name, PrintSchemaNames.IntegerType, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reads the smallest margin a printer supports at one edge.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <param name="edge">The edge: left, top, right or bottom.</param>
    /// <returns>The margin in microns; zero when the printer does not state it.</returns>
    private static int Margin(IppGroup printer, string edge)
    {
        var smallest = int.MaxValue;
        foreach (var value in printer.Find($"media-{edge}-margin{Supported}")?.Values ?? [])
        {
            smallest = value is int margin ? Math.Min(smallest, margin) : smallest;
        }

        return smallest == int.MaxValue ? 0 : smallest * MicronsPerUnit;
    }
}
