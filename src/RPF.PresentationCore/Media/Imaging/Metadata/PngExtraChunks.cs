// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Parses and builds the <c>zTXt</c> and <c>sPLT</c> chunks; the WIC documentation does not list them, so RPF names their fields like the documented blocks.</summary>
internal static class PngExtraChunks
{
    /// <summary>The name of the keyword field of a zTXt block.</summary>
    internal const string KeywordField = "Keyword";

    /// <summary>The name of the text field of a zTXt block.</summary>
    internal const string TextField = "TextEntry";

    /// <summary>The name of the palette name field of an sPLT block.</summary>
    internal const string PaletteNameField = "PaletteName";

    /// <summary>The name of the sample depth field of an sPLT block.</summary>
    internal const string SampleDepthField = "SampleDepth";

    /// <summary>The name of the entries field of an sPLT block: the raw entry bytes.</summary>
    internal const string EntriesField = "Entries";

    /// <summary>The number of bytes after the first NUL: a compression method or sample depth byte and the data.</summary>
    private const int HeaderTail = 2;

    /// <summary>The number of bytes of an sPLT entry with 8-bit samples: four samples and a 16-bit frequency.</summary>
    private const int EntrySize8 = 6;

    /// <summary>The number of bytes of an sPLT entry with 16-bit samples.</summary>
    private const int EntrySize16 = 10;

    /// <summary>The sample depth of the 8-bit form.</summary>
    private const byte Depth8 = 8;

    /// <summary>The sample depth of the 16-bit form.</summary>
    private const byte Depth16 = 16;

    /// <summary>The largest keyword length of a PNG text chunk.</summary>
    private const int MaxKeywordLength = 79;

    /// <summary>Parses the fields of a zTXt chunk.</summary>
    /// <param name="data">The chunk data: a keyword, a compression method and a zlib stream.</param>
    /// <returns>The block with the keyword and the inflated Latin-1 text, or null when the chunk is malformed.</returns>
    internal static MetadataNode? ReadCompressedText(ReadOnlySpan<byte> data)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0 || data.Length < separator + HeaderTail || data[separator + 1] != 0 || !PngTextChunks.TryInflate(data[(separator + HeaderTail)..], out var text))
        {
            return null;
        }

        var block = new MetadataNode { Format = "zTXt" };
        block.Values.Add(KeywordField, Encoding.Latin1.GetString(data[..separator]));
        block.Values.Add(TextField, Encoding.Latin1.GetString(text));
        return block;
    }

    /// <summary>Builds the data of a zTXt chunk from a block.</summary>
    /// <param name="block">The block with the keyword and the text.</param>
    /// <returns>The chunk data, or null when a field is missing or does not fit Latin-1 storage.</returns>
    internal static byte[]? BuildCompressedText(MetadataNode block)
    {
        return block.Values.GetValueOrDefault(KeywordField) is not string { Length: > 0 and <= MaxKeywordLength } keyword
            || block.Values.GetValueOrDefault(TextField) is not string text || !IsLatin(keyword) || !IsLatin(text)
            ? null
            : [.. Encoding.Latin1.GetBytes(keyword), 0x00, 0x00, .. PngTextChunks.Deflate(Encoding.Latin1.GetBytes(text))];
    }

    /// <summary>Parses the fields of an sPLT chunk.</summary>
    /// <param name="data">The chunk data: a palette name, a sample depth and the entries.</param>
    /// <returns>The block, or null when the chunk is malformed.</returns>
    internal static MetadataNode? ReadSuggestedPalette(ReadOnlySpan<byte> data)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0 || data.Length < separator + HeaderTail)
        {
            return null;
        }

        var depth = data[separator + 1];
        var entries = data[(separator + HeaderTail)..];
        if (!IsValidEntries(depth, entries.Length))
        {
            return null;
        }

        var block = new MetadataNode { Format = "sPLT" };
        block.Values.Add(PaletteNameField, Encoding.Latin1.GetString(data[..separator]));
        block.Values.Add(SampleDepthField, depth);
        block.Values.Add(EntriesField, entries.ToArray());
        return block;
    }

    /// <summary>Builds the data of an sPLT chunk from a block.</summary>
    /// <param name="block">The block with the palette name, the sample depth and the entries.</param>
    /// <returns>The chunk data, or null when a field is missing or inconsistent.</returns>
    internal static byte[]? BuildSuggestedPalette(MetadataNode block)
    {
        return block.Values.GetValueOrDefault(PaletteNameField) is not string { Length: > 0 and <= MaxKeywordLength } name || !IsLatin(name)
            || block.Values.GetValueOrDefault(SampleDepthField) is not byte depth
            || block.Values.GetValueOrDefault(EntriesField) is not byte[] entries || !IsValidEntries(depth, entries.Length)
            ? null
            : [.. Encoding.Latin1.GetBytes(name), 0x00, depth, .. entries];
    }

    /// <summary>Checks the entry bytes against the sample depth.</summary>
    /// <param name="depth">The sample depth.</param>
    /// <param name="length">The number of entry bytes.</param>
    /// <returns>Whether the depth is 8 or 16 and the bytes hold whole entries.</returns>
    private static bool IsValidEntries(byte depth, int length) => depth switch
    {
        Depth8 => length % EntrySize8 == 0,
        Depth16 => length % EntrySize16 == 0,
        _ => false,
    };

    /// <summary>Determines whether a string can be stored as Latin-1 text without NUL characters.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether every character is in Latin-1 and none is a NUL.</returns>
    private static bool IsLatin(string text)
    {
        foreach (var character in text)
        {
            if (character is > 'ÿ' or '\0')
            {
                return false;
            }
        }

        return true;
    }
}
