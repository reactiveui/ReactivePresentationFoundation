// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Decides, chunk by chunk, how the new metadata of a PNG file is stored in the space of the existing chunks.</summary>
/// <param name="original">The metadata read from the original file.</param>
/// <param name="edited">The new metadata.</param>
internal sealed class PngInPlacePlan(MetadataNode original, MetadataNode edited)
{
    /// <summary>The size of a chunk around its data.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The number of bytes after the keyword of an iTXt chunk before the language tag.</summary>
    private const int FlagsSize = 2;

    /// <summary>The type of the private ancillary chunk that fills space freed by shorter metadata.</summary>
    private const string PaddingType = "rpAd";

    /// <summary>The block of Latin-1 text chunks.</summary>
    private const string TextBlock = "tEXt";

    /// <summary>The block of UTF-8 text chunks.</summary>
    private const string InternationalBlock = "iTXt";

    /// <summary>The block of the embedded profile.</summary>
    private const string ProfileBlock = "iCCP";

    /// <summary>The block of compressed Latin-1 text chunks.</summary>
    private const string CompressedBlock = "zTXt";

    /// <summary>The block of suggested palette chunks.</summary>
    private const string PaletteBlock = "sPLT";

    /// <summary>The name of the XMP block.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>The keyword of the iTXt chunk that carries an XMP packet.</summary>
    private const string XmpKeyword = "XML:com.adobe.xmp";

    /// <summary>The start of the key of an item addressed by a string identifier.</summary>
    private const string StringKeyPrefix = "{str=";

    /// <summary>The chunks or keywords that were already handled; only the first of a repeated one is addressable.</summary>
    private readonly HashSet<string> _seen = [];

    /// <summary>The number of non-XMP international text chunks seen so far.</summary>
    private int _internationalCount;

    /// <summary>The number of compressed text chunks seen so far.</summary>
    private int _compressedCount;

    /// <summary>The number of suggested palette chunks seen so far.</summary>
    private int _paletteCount;

    /// <summary>Gets a value indicating whether a change does not fit its chunk.</summary>
    internal bool Failed { get; private set; }

    /// <summary>Gets the keyword of the iTXt chunk that carries an XMP packet.</summary>
    private static ReadOnlySpan<byte> XmpKeywordBytes => "XML:com.adobe.xmp"u8;

    /// <summary>Plans the replacement of one chunk.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk including header and CRC.</param>
    /// <param name="colorType">The color type of the image, or -1.</param>
    /// <returns>The replacement bytes of the same size, or null when the chunk stays as it is.</returns>
    internal byte[]? Replace(string type, ReadOnlySpan<byte> data, int total, int colorType)
    {
        if (type == TextBlock)
        {
            return ReplaceText(data, total);
        }

        if (type == InternationalBlock)
        {
            return ReplaceInternational(data, total);
        }

        if (type == ProfileBlock)
        {
            return ReplaceProfile(total);
        }

        if (type == CompressedBlock)
        {
            return ReplaceCompressed(data, total);
        }

        if (type == PaletteBlock)
        {
            return ReplacePalette(data, total);
        }

        return PngFixedChunks.IsFixed(type) ? ReplaceFixed(type, data, total, colorType) : null;
    }

    /// <summary>Builds a complete chunk with its CRC.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <returns>The chunk bytes.</returns>
    private static byte[] Chunk(string type, ReadOnlySpan<byte> data)
    {
        using var output = new MemoryStream();
        BgraPngEncoder.WriteChunk(output, Encoding.ASCII.GetBytes(type), data);
        return output.ToArray();
    }

    /// <summary>Builds a padding chunk that occupies the given number of bytes.</summary>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The chunk bytes.</returns>
    private static byte[] Padding(int total) => Chunk(PaddingType, new byte[total - ChunkOverhead]);

    /// <summary>Gets the key of the next block of a repeated name and advances the counter.</summary>
    /// <param name="name">The block name.</param>
    /// <param name="count">The number of blocks of the name seen so far.</param>
    /// <returns>The key of the block: the name, then <c>name[1]</c>, <c>name[2]</c>.</returns>
    private static string NextKey(string name, ref int count)
    {
        var key = count == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}[{count}]");
        count++;
        return key;
    }

    /// <summary>Checks that a key is the only one of a block that an edited block lacks.</summary>
    /// <param name="before">The original block.</param>
    /// <param name="after">The edited block.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether the edited block has every other key of the original block.</returns>
    private static bool IsOnlyMissingKey(MetadataNode before, MetadataNode after, string key)
    {
        foreach (var name in before.Values.Keys)
        {
            if (!after.Values.ContainsKey(name) && !string.Equals(name, key, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that a text survives Latin-1 storage.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether the text is Latin-1 without NUL characters.</returns>
    private static bool IsLatin(string text) => !text.Contains('\0') && Encoding.Latin1.GetString(Encoding.Latin1.GetBytes(text)) == text;

    /// <summary>Gets a nested block.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>The block, or null.</returns>
    private static MetadataNode? Block(MetadataNode root, string name) => root.Values.GetValueOrDefault(name) as MetadataNode;

    /// <summary>Gets the end of the header of an iTXt chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="keywordEnd">The position of the NUL after the keyword.</param>
    /// <returns>The position of the text, or -1 when the chunk is incomplete or compressed.</returns>
    private static int TextStart(ReadOnlySpan<byte> data, int keywordEnd)
    {
        if (data.Length < keywordEnd + 1 + FlagsSize || data[keywordEnd + 1] != 0)
        {
            return -1;
        }

        var rest = data[(keywordEnd + 1 + FlagsSize)..];
        var languageEnd = rest.IndexOf((byte)0);
        if (languageEnd < 0)
        {
            return -1;
        }

        var translatedEnd = rest[(languageEnd + 1)..].IndexOf((byte)0);
        return translatedEnd < 0 ? -1 : keywordEnd + 1 + FlagsSize + languageEnd + 1 + translatedEnd + 1;
    }

    /// <summary>Plans a tEXt chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceText(ReadOnlySpan<byte> data, int total)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0)
        {
            return null;
        }

        var keyword = Encoding.Latin1.GetString(data[..separator]);
        var change = FindText(TextBlock, keyword);
        if (change is null)
        {
            return null;
        }

        if (change.Value.Removed)
        {
            // An entry whose keyword was changed stays in its chunk under the new keyword.
            return FindRenamedText(keyword) is var (renamed, moved)
                ? TextChunk(total, renamed, moved)
                : Padding(total);
        }

        return change.Value.Text is { } text ? TextChunk(total, keyword, text) : Fail();
    }

    /// <summary>Builds the replacement of a tEXt chunk.</summary>
    /// <param name="total">The size of the old chunk.</param>
    /// <param name="keyword">The keyword.</param>
    /// <param name="text">The text.</param>
    /// <returns>The replacement, or null when the keyword or the text is not Latin-1 or the chunk does not fit.</returns>
    private byte[]? TextChunk(int total, string keyword, string text) => IsLatin(keyword) && IsLatin(text)
        ? Fit(total, Chunk(TextBlock, [.. Encoding.Latin1.GetBytes(keyword), 0x00, .. Encoding.Latin1.GetBytes(text)]))
        : Fail();

    /// <summary>
    /// Finds the entry that took the place of a keyword the edited text block no longer has: the only keyword of the edited block
    /// that the original block does not have, when the given keyword is the only one of the original block that the edited block lacks.
    /// </summary>
    /// <param name="keyword">The keyword of the chunk.</param>
    /// <returns>The new keyword and its text, or null when the entry was removed and not renamed.</returns>
    private (string Keyword, string Text)? FindRenamedText(string keyword)
    {
        if (Block(original, TextBlock) is not { } before || Block(edited, TextBlock) is not { } after || !IsOnlyMissingKey(before, after, MetadataNode.StringKey(keyword)))
        {
            return null;
        }

        (string Keyword, string Text)? found = null;
        foreach (var (name, value) in after.Values)
        {
            if (before.Values.ContainsKey(name))
            {
                continue;
            }

            if (found is not null || value is not string text || !name.StartsWith(StringKeyPrefix, StringComparison.Ordinal) || !name.EndsWith('}'))
            {
                return null;
            }

            found = (name[StringKeyPrefix.Length..^1], text);
        }

        return found;
    }

    /// <summary>Plans an iTXt chunk, which is a text entry or the XMP packet.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceInternational(ReadOnlySpan<byte> data, int total)
    {
        var separator = data.IndexOf((byte)0);
        var textStart = separator <= 0 ? -1 : TextStart(data, separator);
        if (textStart >= 0 && data[..separator].SequenceEqual(XmpKeywordBytes))
        {
            return ReplaceXmp(data, textStart, total);
        }

        if (!PngTextChunks.TryReadInternational(data, out var before) || (string)before.Values[PngTextChunks.KeywordField] == XmpKeyword)
        {
            return null;
        }

        var key = _internationalCount == 0 ? InternationalBlock : string.Create(CultureInfo.InvariantCulture, $"{InternationalBlock}[{_internationalCount}]");
        _internationalCount++;
        var after = Block(edited, key);
        if (after is null)
        {
            return Padding(total);
        }

        if (MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        return PngTextChunks.BuildInternational(after) is { } built ? Fit(total, Chunk(InternationalBlock, built)) : Fail();
    }

    /// <summary>Plans the embedded profile chunk: the profile is deflated again and the CRC recomputed.</summary>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceProfile(int total)
    {
        if (!_seen.Add(ProfileBlock) || Block(original, ProfileBlock) is not { } before)
        {
            return null;
        }

        var after = Block(edited, ProfileBlock);
        if (after is null)
        {
            return Padding(total);
        }

        if (MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        return PngTextChunks.BuildProfile(after) is { } built ? Fit(total, Chunk(ProfileBlock, built)) : Fail();
    }

    /// <summary>Plans a zTXt chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceCompressed(ReadOnlySpan<byte> data, int total)
    {
        if (PngExtraChunks.ReadCompressedText(data) is not { } before)
        {
            return null;
        }

        var after = Block(edited, NextKey(CompressedBlock, ref _compressedCount));
        if (after is null)
        {
            return Padding(total);
        }

        if (MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        return PngExtraChunks.BuildCompressedText(after) is { } built ? Fit(total, Chunk(CompressedBlock, built)) : Fail();
    }

    /// <summary>Plans an sPLT chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplacePalette(ReadOnlySpan<byte> data, int total)
    {
        if (PngExtraChunks.ReadSuggestedPalette(data) is not { } before)
        {
            return null;
        }

        var after = Block(edited, NextKey(PaletteBlock, ref _paletteCount));
        if (after is null)
        {
            return Padding(total);
        }

        if (MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        return PngExtraChunks.BuildSuggestedPalette(after) is { } built ? Fit(total, Chunk(PaletteBlock, built)) : Fail();
    }

    /// <summary>Plans the XMP chunk, rewriting the packet with new padding so that it fills the chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="textStart">The position of the packet in the chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceXmp(ReadOnlySpan<byte> data, int textStart, int total)
    {
        if (!_seen.Add(XmpBlock) || Block(original, XmpBlock) is not { } before)
        {
            return null;
        }

        var after = Block(edited, XmpBlock);
        if (after is not null && MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        if (after is null)
        {
            return Padding(total);
        }

        var capacity = data.Length - textStart;
        var bare = XmpMetadataWriter.Write(after, 0);
        return bare.Length > capacity ? Fail() : Chunk(InternationalBlock, [.. data[..textStart], .. XmpMetadataWriter.Write(after, capacity - bare.Length)]);
    }

    /// <summary>Plans a fixed-layout chunk.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="total">The size of the whole chunk.</param>
    /// <param name="colorType">The color type of the image.</param>
    /// <returns>The replacement, or null when unchanged.</returns>
    private byte[]? ReplaceFixed(string type, ReadOnlySpan<byte> data, int total, int colorType)
    {
        if (!_seen.Add(type) || Block(original, type) is not { } before)
        {
            return null;
        }

        var after = Block(edited, type);
        if (after is not null && MetadataEquality.NodesEqual(before, after))
        {
            return null;
        }

        if (after is null)
        {
            return Padding(total);
        }

        return PngFixedChunks.Build(type, after, colorType) is { } built && built.Length <= data.Length
            ? Fit(total, Chunk(type, built))
            : Fail();
    }

    /// <summary>Finds what changed for a text keyword.</summary>
    /// <param name="block">The text block name.</param>
    /// <param name="keyword">The keyword.</param>
    /// <returns>The change, or null when the entry is unchanged or not addressable.</returns>
    private (bool Removed, string? Text)? FindText(string block, string keyword)
    {
        var key = MetadataNode.StringKey(keyword);
        if (!_seen.Add($"{block}\0{keyword}") || Block(original, block)?.Values.GetValueOrDefault(key) is not string before)
        {
            return null;
        }

        var after = Block(edited, block)?.Values.GetValueOrDefault(key);
        if (after is null)
        {
            return (true, null);
        }

        return after is string text && text == before ? null : (false, after as string);
    }

    /// <summary>Makes a replacement chunk exactly as large as the old one, using a padding chunk for the difference.</summary>
    /// <param name="total">The size of the old chunk.</param>
    /// <param name="chunk">The new chunk.</param>
    /// <returns>The replacement, or null when it is larger, or smaller by less than a padding chunk.</returns>
    private byte[]? Fit(int total, byte[] chunk)
    {
        if (chunk.Length == total)
        {
            return chunk;
        }

        return chunk.Length + ChunkOverhead > total ? Fail() : [.. chunk, .. Padding(total - chunk.Length)];
    }

    /// <summary>Records that a change does not fit.</summary>
    /// <returns>Always null.</returns>
    private byte[]? Fail()
    {
        Failed = true;
        return null;
    }
}
