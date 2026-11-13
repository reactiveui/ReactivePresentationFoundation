// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Printing.Spooling.Schema;

/// <summary>Describes what a print device can do, in the terms of the Print Schema.</summary>
internal sealed class PrintDeviceDescription
{
    /// <summary>The largest number of copies of the generic device.</summary>
    private const int GenericMaxCopies = 9999;

    /// <summary>The resolution of the generic device, in dots per inch.</summary>
    private const int GenericResolution = 600;

    /// <summary>The media sizes of the generic device with their widths and heights in microns; A4 and Letter come first.</summary>
    private static readonly (string Name, int Width, int Height)[] GenericMedia =
    [
        (nameof(PageMediaSizeName.ISOA4), 210_000, 297_000),
        (nameof(PageMediaSizeName.NorthAmericaLetter), 215_900, 279_400),
        (nameof(PageMediaSizeName.NorthAmericaLegal), 215_900, 355_600),
        (nameof(PageMediaSizeName.ISOA3), 297_000, 420_000),
        (nameof(PageMediaSizeName.ISOA5), 148_000, 210_000),
        (nameof(PageMediaSizeName.NorthAmericaExecutive), 184_150, 266_700),
        (nameof(PageMediaSizeName.JISB5), 182_000, 257_000),
    ];

    /// <summary>The pages-per-sheet counts of the generic device.</summary>
    private static readonly int[] GenericPagesPerSheet = [1, 2, 4, 6, 9, 16];

    /// <summary>Initializes a new instance of the <see cref="PrintDeviceDescription"/> class.</summary>
    /// <param name="features">The features of the device.</param>
    /// <param name="maxCopies">The largest number of copies.</param>
    /// <param name="margins">The edges of the media the device cannot print on, in microns: left, top, right and bottom.</param>
    internal PrintDeviceDescription(IReadOnlyList<PrintDeviceFeature> features, int maxCopies, (int Left, int Top, int Right, int Bottom) margins)
    {
        Features = features;
        MaxCopies = maxCopies;
        Margins = margins;
    }

    /// <summary>Gets the features of the device.</summary>
    internal IReadOnlyList<PrintDeviceFeature> Features { get; }

    /// <summary>Gets the largest number of copies.</summary>
    internal int MaxCopies { get; }

    /// <summary>Gets the edges of the media the device cannot print on, in microns.</summary>
    internal (int Left, int Top, int Right, int Bottom) Margins { get; }

    /// <summary>Describes a device that prints the common media sizes edge to edge, in color, on one or both sides.</summary>
    /// <param name="isMetric">True to make A4 the default media size; false for Letter.</param>
    /// <returns>The description.</returns>
    internal static PrintDeviceDescription CreateGeneric(bool isMetric)
    {
        List<PrintDeviceOption> media = [];
        foreach (var (name, width, height) in GenericMedia)
        {
            media.Add(Media(name, width, height));
        }

        if (!isMetric)
        {
            // Letter is the second entry; it becomes the default.
            (media[0], media[1]) = (media[1], media[0]);
        }

        var resolution = GenericResolution.ToString(CultureInfo.InvariantCulture);
        List<PrintDeviceOption> pagesPerSheet = [];
        foreach (var count in GenericPagesPerSheet)
        {
            pagesPerSheet.Add(new(null, [new("PagesPerSheet", PrintSchemaNames.IntegerType, count.ToString(CultureInfo.InvariantCulture))]));
        }

        return new(
            [
                new(PrintSchemaNames.PageMediaSize, media),
                Named(PrintSchemaNames.PageOrientation, nameof(PageOrientation.Portrait), nameof(PageOrientation.Landscape)),
                Named("PageOutputColor", nameof(OutputColor.Color), nameof(OutputColor.Grayscale), nameof(OutputColor.Monochrome)),
                Named("PageOutputQuality", nameof(OutputQuality.Normal), nameof(OutputQuality.Draft), nameof(OutputQuality.High)),
                new(
                    nameof(PageResolution),
                    [new(null, [new("ResolutionX", PrintSchemaNames.IntegerType, resolution), new("ResolutionY", PrintSchemaNames.IntegerType, resolution)])]),
                Named("DocumentCollate", nameof(Collation.Collated), nameof(Collation.Uncollated)),
                Named("JobDuplexAllDocumentsContiguously", nameof(Duplexing.OneSided), nameof(Duplexing.TwoSidedLongEdge), nameof(Duplexing.TwoSidedShortEdge)),
                Named("JobPageOrder", nameof(PageOrder.Standard), nameof(PageOrder.Reverse)),
                new("JobNUpAllDocumentsContiguously", pagesPerSheet),
            ],
            GenericMaxCopies,
            (0, 0, 0, 0));
    }

    /// <summary>Finds a feature of the device.</summary>
    /// <param name="name">The name of the feature.</param>
    /// <returns>The feature; null when the device does not have it.</returns>
    internal PrintDeviceFeature? Find(string name)
    {
        foreach (var feature in Features)
        {
            if (string.Equals(feature.Name, name, StringComparison.Ordinal))
            {
                return feature;
            }
        }

        return null;
    }

    /// <summary>Creates a media size option.</summary>
    /// <param name="name">The name of the media size.</param>
    /// <param name="width">The width in microns.</param>
    /// <param name="height">The height in microns.</param>
    /// <returns>The option.</returns>
    private static PrintDeviceOption Media(string name, int width, int height) =>
        new(
            name,
            [
                new(PrintSchemaNames.MediaSizeWidth, PrintSchemaNames.IntegerType, width.ToString(CultureInfo.InvariantCulture)),
                new(PrintSchemaNames.MediaSizeHeight, PrintSchemaNames.IntegerType, height.ToString(CultureInfo.InvariantCulture)),
            ]);

    /// <summary>Creates a feature whose options their names identify.</summary>
    /// <param name="name">The name of the feature.</param>
    /// <param name="options">The names of the options, the default first.</param>
    /// <returns>The feature.</returns>
    private static PrintDeviceFeature Named(string name, params ReadOnlySpan<string> options)
    {
        var list = new PrintDeviceOption[options.Length];
        for (var index = 0; index < list.Length; index++)
        {
            list[index] = new(options[index]);
        }

        return new(name, list);
    }
}
