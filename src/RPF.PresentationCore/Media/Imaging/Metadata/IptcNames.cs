// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Maps the IPTC-NAA application record dataset numbers to the item names of the WIC IPTC block.</summary>
internal static class IptcNames
{
    /// <summary>The dataset names in dataset order; the Windows Imaging Component documentation names the seven datasets the photo policies use.</summary>
    private static readonly (byte Dataset, string Name)[] Names =
    [
        (0, "record version"),
        (5, "object name"),
        (7, "edit status"),
        (10, "urgency"),
        (15, "category"),
        (20, "supplemental category"),
        (25, "keywords"),
        (40, "special instructions"),
        (55, "date created"),
        (60, "time created"),
        (65, "originating program"),
        (70, "program version"),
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
}
