// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Maps the IPTC-NAA application record dataset numbers to the item names of the WIC IPTC block.</summary>
internal static class IptcNames
{
    /// <summary>The record version dataset, a 16-bit number.</summary>
    internal const byte RecordVersion = 0;

    /// <summary>The rasterized caption dataset, a 460-byte bitmap.</summary>
    internal const byte RasterizedCaption = 125;

    /// <summary>The object data preview file format dataset, a 16-bit number.</summary>
    internal const byte PreviewFormat = 200;

    /// <summary>The object data preview file format version dataset, a 16-bit number.</summary>
    internal const byte PreviewFormatVersion = 201;

    /// <summary>The object data preview data dataset, binary data.</summary>
    internal const byte PreviewData = 202;

    /// <summary>The dataset names of the IPTC-NAA application record; the WIC documentation names only the seven datasets the photo policies use.</summary>
    private static readonly (byte Dataset, string Name)[] Names =
    [
        (0, "record version"),
        (3, "object type reference"),
        (4, "object attribute reference"),
        (5, "object name"),
        (7, "edit status"),
        (8, "editorial update"),
        (10, "urgency"),
        (12, "subject reference"),
        (15, "category"),
        (20, "supplemental category"),
        (22, "fixture identifier"),
        (25, "keywords"),
        (26, "content location code"),
        (27, "content location name"),
        (30, "release date"),
        (35, "release time"),
        (37, "expiration date"),
        (38, "expiration time"),
        (40, "special instructions"),
        (42, "action advised"),
        (45, "reference service"),
        (47, "reference date"),
        (50, "reference number"),
        (55, "date created"),
        (60, "time created"),
        (62, "digital creation date"),
        (63, "digital creation time"),
        (65, "originating program"),
        (70, "program version"),
        (75, "object cycle"),
        (80, "by-line"),
        (85, "by-line title"),
        (90, "city"),
        (92, "sub-location"),
        (95, "province/state"),
        (100, "country/primary location code"),
        (101, "country/primary location name"),
        (103, "original transmission reference"),
        (105, "headline"),
        (110, "credit"),
        (115, "source"),
        (116, "copyright notice"),
        (118, "contact"),
        (120, "caption"),
        (122, "writer/editor"),
        (125, "rasterized caption"),
        (130, "image type"),
        (131, "image orientation"),
        (135, "language identifier"),
        (150, "audio type"),
        (151, "audio sampling rate"),
        (152, "audio sampling resolution"),
        (153, "audio duration"),
        (154, "audio outcue"),
        (200, "objectdata preview file format"),
        (201, "objectdata preview file format version"),
        (202, "objectdata preview data"),
        (120, "caption/abstract"),
    ];

    /// <summary>Finds the dataset number of an item name.</summary>
    /// <param name="name">The item name, compared without regard to case.</param>
    /// <param name="dataset">The dataset number.</param>
    /// <returns>Whether the name is a known IPTC item name.</returns>
    internal static bool TryGetDataset(string name, out byte dataset)
    {
        foreach (var (number, candidate) in Names)
        {
            if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase))
            {
                dataset = number;
                return true;
            }
        }

        dataset = 0;
        return false;
    }

    /// <summary>Determines whether a dataset holds a 16-bit binary number.</summary>
    /// <param name="dataset">The dataset number.</param>
    /// <returns>Whether the dataset is the record version or a preview format number.</returns>
    internal static bool IsNumber(byte dataset) => dataset is RecordVersion or PreviewFormat or PreviewFormatVersion;

    /// <summary>Determines whether a dataset holds binary data returned as a byte array.</summary>
    /// <param name="dataset">The dataset number.</param>
    /// <returns>Whether the dataset is the rasterized caption or the preview data.</returns>
    internal static bool IsBinary(byte dataset) => dataset is RasterizedCaption or PreviewData;
}
