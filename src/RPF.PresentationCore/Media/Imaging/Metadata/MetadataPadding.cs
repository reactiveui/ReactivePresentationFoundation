// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Handles the <c>PaddingSchema:Padding</c> item of the IFD, EXIF, GPS and XMP blocks, which asks an encoder for room that fast metadata encoding can use later.</summary>
internal static class MetadataPadding
{
    /// <summary>The name of the padding item, as the "Overview of Reading and Writing Image Metadata" page of the WIC documentation gives it.</summary>
    internal const string PaddingPropertyName = "PaddingSchema:Padding";

    /// <summary>The tag of the directory entry that holds the padding of a directory: UNDEFINED bytes that directly follow the directory.</summary>
    internal const ushort Tag = 0xEA1C;

    /// <summary>The largest padding an encoder writes into one block.</summary>
    private const uint MaxPadding = 1 << 20;

    /// <summary>The blocks that support padding.</summary>
    private static readonly string[] PaddingFormats = ["ifd", "exif", "gps", "xmp"];

    /// <summary>Determines whether a name is the padding item.</summary>
    /// <param name="name">The item name.</param>
    /// <returns>Whether the name is <c>PaddingSchema:Padding</c>, ignoring case.</returns>
    internal static bool IsKey(string name) => string.Equals(name, PaddingPropertyName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Determines whether a block can carry padding.</summary>
    /// <param name="format">The WIC short name of the block.</param>
    /// <returns>Whether the block is an IFD, EXIF, GPS or XMP block.</returns>
    internal static bool Supports(string? format) => format is not null && Array.IndexOf(PaddingFormats, format) >= 0;

    /// <summary>Gets the padding a block asks for.</summary>
    /// <param name="block">The block, or null.</param>
    /// <returns>The padding in bytes, or zero.</returns>
    internal static int Of(MetadataNode? block) =>
        block is not null && block.Values.TryGetValue(PaddingPropertyName, out var value) && value is uint padding ? (int)Math.Min(padding, MaxPadding) : 0;

    /// <summary>Removes the padding items and the padding entries from a block and the blocks below it.</summary>
    /// <param name="block">The block, which is changed.</param>
    internal static void Strip(MetadataNode block)
    {
        _ = block.Values.Remove(PaddingPropertyName);
        _ = block.Values.Remove(MetadataNode.ItemKey("ushort", Tag));
        foreach (var value in block.Values.Values)
        {
            if (value is MetadataNode child)
            {
                Strip(child);
            }
        }
    }

    /// <summary>Copies a block without its padding.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The copy without padding items and padding entries.</returns>
    internal static MetadataNode WithoutPadding(MetadataNode block)
    {
        var copy = block.Copy();
        Strip(copy);
        return copy;
    }
}
