// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the quantization tables that a frame's metadata asks a JPEG encoder to write.</summary>
internal static class JpegQuantization
{
    /// <summary>The name of the block that holds the luminance table.</summary>
    internal const string LuminanceBlock = "luminance";

    /// <summary>The name of the block that holds the chrominance table.</summary>
    internal const string ChrominanceBlock = "chrominance";

    /// <summary>The name of the item that holds the table entries.</summary>
    private const string EntryItem = "TableEntry";

    /// <summary>Reads a table from the metadata of a frame.</summary>
    /// <param name="metadata">The frame metadata, or null.</param>
    /// <param name="block">The block name: <see cref="LuminanceBlock"/> or <see cref="ChrominanceBlock"/>.</param>
    /// <returns>The table in natural order, or null when the metadata is not JPEG metadata or has no such table.</returns>
    /// <exception cref="ArgumentException">The table does not have 64 entries from 1 to 255.</exception>
    internal static int[]? ReadTable(BitmapMetadata? metadata, string block)
    {
        if (metadata is not { FormatName: "jpg" } || !metadata.RootNode.Values.TryGetValue(block, out var node)
            || node is not MetadataNode table || !table.Values.TryGetValue(EntryItem, out var entries))
        {
            return null;
        }

        if (entries is not byte[] { Length: JpegHeaders.BlockArea } zigzag)
        {
            throw new ArgumentException("A JPEG quantization table has 64 entries of one byte each.", nameof(metadata));
        }

        return ToNaturalOrder(zigzag);
    }

    /// <summary>Converts the entries of a table from zigzag to natural order.</summary>
    /// <param name="zigzag">The 64 entries in zigzag order.</param>
    /// <returns>The entries in natural order.</returns>
    /// <exception cref="ArgumentException">An entry is zero.</exception>
    private static int[] ToNaturalOrder(byte[] zigzag)
    {
        var natural = new int[JpegHeaders.BlockArea];
        for (var i = 0; i < zigzag.Length; i++)
        {
            if (zigzag[i] == 0)
            {
                throw new ArgumentException("A JPEG quantization table entry cannot be zero.", nameof(zigzag));
            }

            natural[JpegTables.ZigZag[i]] = zigzag[i];
        }

        return natural;
    }
}
