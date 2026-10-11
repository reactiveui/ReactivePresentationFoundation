// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Printing.Interop;
using System.Printing.Spooling.Schema;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Describes a Windows printer for the print schema from what its driver says the device can do.</summary>
internal static class WinSpoolDeviceReader
{
    /// <summary>The number of microns in a tenth of a millimeter, the unit the driver gives paper sizes in.</summary>
    private const int MicronsPerUnit = 100;

    /// <summary>The DEVMODE value of a landscape page.</summary>
    private const short Landscape = 2;

    /// <summary>The DEVMODE value of color output.</summary>
    private const short Color = 2;

    /// <summary>The DEVMODE value of collated copies.</summary>
    private const short Collated = 1;

    /// <summary>The DEVMODE value of printing on both sides, turned at the long edge.</summary>
    private const short DuplexLongEdge = 2;

    /// <summary>The DEVMODE value of printing on both sides, turned at the short edge.</summary>
    private const short DuplexShortEdge = 3;

    /// <summary>Describes a printer.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings of the printer, which decide the option that comes first in each feature; may be null.</param>
    /// <returns>The description.</returns>
    internal static PrintDeviceDescription Read(WinDeviceCapabilities capabilities, DevMode? defaults)
    {
        List<PrintDeviceFeature> features = [];
        AddFeature(features, PrintSchemaNames.PageMediaSize, ReadMedia(capabilities, defaults?.PaperSize ?? 0));
        AddFeature(features, PrintSchemaNames.PageOrientation, ReadOrientations(capabilities, defaults));
        AddFeature(features, "PageOutputColor", ReadColors(capabilities, defaults));
        AddFeature(features, nameof(PageResolution), ReadResolutions(capabilities, defaults));
        AddFeature(features, "DocumentCollate", ReadCollation(capabilities, defaults));
        AddFeature(features, "JobDuplexAllDocumentsContiguously", ReadDuplex(capabilities, defaults));
        return new(features, Math.Max(1, capabilities.MaxCopies), capabilities.Margins);
    }

    /// <summary>Adds a feature that has options.</summary>
    /// <param name="features">The features.</param>
    /// <param name="name">The name of the feature.</param>
    /// <param name="options">The options, the default one first.</param>
    private static void AddFeature(List<PrintDeviceFeature> features, string name, List<PrintDeviceOption> options)
    {
        if (options.Count == 0)
        {
            return;
        }

        features.Add(new(name, options));
    }

    /// <summary>Creates named options, with the default one first.</summary>
    /// <param name="defaultIndex">The index of the default option among the names.</param>
    /// <param name="names">The names of the options.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> Named(int defaultIndex, params ReadOnlySpan<string> names)
    {
        List<PrintDeviceOption> options = [];
        foreach (var name in names)
        {
            options.Add(new(name));
        }

        MoveFirst(options, defaultIndex);
        return options;
    }

    /// <summary>Moves an option to the front, which makes it the default.</summary>
    /// <param name="options">The options.</param>
    /// <param name="index">The index of the option; an index outside the options moves nothing.</param>
    private static void MoveFirst(List<PrintDeviceOption> options, int index)
    {
        if (index <= 0 || index >= options.Count)
        {
            return;
        }

        var option = options[index];
        options.RemoveAt(index);
        options.Insert(0, option);
    }

    /// <summary>Reads the paper sizes the print schema has a name for.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaultCode">The DMPAPER code of the default paper.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadMedia(WinDeviceCapabilities capabilities, short defaultCode)
    {
        List<PrintDeviceOption> options = [];
        var defaultIndex = -1;
        foreach (var (code, _, width, height) in capabilities.Papers)
        {
            if (!DevModePaperSizes.TryGetName(code, out var name) || width <= 0 || height <= 0)
            {
                continue;
            }

            defaultIndex = code == defaultCode ? options.Count : defaultIndex;
            options.Add(new(
                name.ToString(),
                [
                    Number(PrintSchemaNames.MediaSizeWidth, width * MicronsPerUnit),
                    Number(PrintSchemaNames.MediaSizeHeight, height * MicronsPerUnit),
                ]));
        }

        MoveFirst(options, defaultIndex);
        return options;
    }

    /// <summary>Reads the orientations.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings; may be null.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadOrientations(WinDeviceCapabilities capabilities, DevMode? defaults) =>
        capabilities.SupportsLandscape
            ? Named(defaults?.Orientation == Landscape ? 1 : 0, nameof(PageOrientation.Portrait), nameof(PageOrientation.Landscape))
            : Named(0, nameof(PageOrientation.Portrait));

    /// <summary>Reads the output colors.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings; may be null.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadColors(WinDeviceCapabilities capabilities, DevMode? defaults)
    {
        if (!capabilities.SupportsColor)
        {
            return Named(0, nameof(OutputColor.Monochrome));
        }

        var isMonochrome = defaults?.HasFields(DevModeFields.Color) == true && defaults.Color != Color;
        return Named(isMonochrome ? 1 : 0, nameof(OutputColor.Color), nameof(OutputColor.Monochrome));
    }

    /// <summary>Reads the resolutions.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings; may be null.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadResolutions(WinDeviceCapabilities capabilities, DevMode? defaults)
    {
        List<PrintDeviceOption> options = [];
        var defaultIndex = -1;
        foreach (var (x, y) in capabilities.Resolutions)
        {
            if (x <= 0 || y <= 0)
            {
                continue;
            }

            defaultIndex = defaults is not null && defaults.PrintQuality == x && defaults.YResolution == y ? options.Count : defaultIndex;
            options.Add(new(null, [Number("ResolutionX", x), Number("ResolutionY", y)]));
        }

        MoveFirst(options, defaultIndex);
        return options;
    }

    /// <summary>Reads the collation options.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings; may be null.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadCollation(WinDeviceCapabilities capabilities, DevMode? defaults) =>
        capabilities.SupportsCollation
            ? Named(defaults?.Collate == Collated ? 1 : 0, nameof(Collation.Uncollated), nameof(Collation.Collated))
            : Named(0, nameof(Collation.Uncollated));

    /// <summary>Reads the options for printing on both sides.</summary>
    /// <param name="capabilities">What the driver says the device can do.</param>
    /// <param name="defaults">The default settings; may be null.</param>
    /// <returns>The options.</returns>
    private static List<PrintDeviceOption> ReadDuplex(WinDeviceCapabilities capabilities, DevMode? defaults)
    {
        if (!capabilities.SupportsDuplex)
        {
            return Named(0, nameof(Duplexing.OneSided));
        }

        // The DEVMODE counts one sided, long edge and short edge from one, in the order of the options.
        var duplex = defaults?.Duplex ?? 0;
        return Named(duplex is DuplexLongEdge or DuplexShortEdge ? duplex - 1 : 0, nameof(Duplexing.OneSided), nameof(Duplexing.TwoSidedLongEdge), nameof(Duplexing.TwoSidedShortEdge));
    }

    /// <summary>Creates a property with an integer value.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The property.</returns>
    private static PrintDeviceScoredProperty Number(string name, int value) => new(name, PrintSchemaNames.IntegerType, value.ToString(CultureInfo.InvariantCulture));
}
