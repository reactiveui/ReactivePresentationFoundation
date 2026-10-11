// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Maps the alternative spellings of a query segment (block aliases, item names, repeated-block indexes) to the key stored in a block.</summary>
internal static class MetadataKeys
{
    /// <summary>The suffix that selects the first of several blocks of one name that holds the following segment.</summary>
    private const string AnyIndex = "[*]";

    /// <summary>The prefix of a string identifier.</summary>
    private const string StringPrefix = "{str=";

    /// <summary>The format of the PNG text block.</summary>
    private const string TextFormat = "tEXt";

    /// <summary>The item that names the keyword of a text block.</summary>
    private const string KeywordItem = "Keyword";

    /// <summary>The format of the Photoshop image resource block.</summary>
    private const string ResourceFormat = "irb";

    /// <summary>Determines whether a segment is an implied block, such as <c>&lt;xmpalt&gt;dc:title</c>.</summary>
    /// <param name="segment">The canonical segment.</param>
    /// <param name="format">The implied block format.</param>
    /// <param name="name">The item name after the implied block.</param>
    /// <returns>Whether the segment starts with an implied block.</returns>
    internal static bool TryParseImplied(string segment, out string format, out string name)
    {
        format = string.Empty;
        name = segment;
        var close = segment.StartsWith('<') ? segment.IndexOf('>') : 0;
        if (close <= 1)
        {
            return false;
        }

        format = segment[1..close];
        name = segment[(close + 1)..];
        return true;
    }

    /// <summary>Gets the key under which a segment is stored in a block, when the segment is an alias or a name.</summary>
    /// <param name="node">The block that owns the entry.</param>
    /// <param name="segment">The canonical segment.</param>
    /// <returns>The stored key, or the segment itself when it needs no mapping.</returns>
    internal static string Map(MetadataNode node, string segment)
    {
        var format = node.Format;
        if (format == "iptc")
        {
            return MapIptc(segment);
        }

        if (format is TextFormat)
        {
            return segment.StartsWith('{') ? segment : MetadataNode.StringKey(segment);
        }

        return format switch
        {
            "ifd" => MapDirectory(segment),
            "exif" => segment == "{ushort=40965}" ? "interop" : segment,
            "app1" => segment switch
            {
                "{ushort=0}" => "ifd",
                "{ushort=1}" => "thumb",
                _ => segment,
            },
            "app13" => segment == "{ushort=0}" ? ResourceFormat : segment,
            ResourceFormat => segment switch
            {
                "{ulonglong=61857348781060}" => "8bimiptc",
                "{ulonglong=61857348781037}" => "8bimResInfo",
                _ => segment,
            },
            _ => segment,
        };
    }

    /// <summary>Finds the entry a segment addresses in a block.</summary>
    /// <param name="node">The block.</param>
    /// <param name="segment">The canonical segment.</param>
    /// <param name="key">The stored key of the entry.</param>
    /// <param name="value">The entry.</param>
    /// <returns>Whether the block has the entry.</returns>
    internal static bool TryFind(MetadataNode node, string segment, out string key, out object? value)
    {
        if (TryParseImplied(segment, out _, out var inner))
        {
            segment = inner;
        }

        if (segment.EndsWith(AnyIndex, StringComparison.Ordinal))
        {
            return TryFindFirst(node, segment[..^AnyIndex.Length], out key, out value);
        }

        var mapped = Map(node, segment);
        if (node.Values.TryGetValue(mapped, out value))
        {
            key = mapped;
            return true;
        }

        key = segment;
        return node.Values.TryGetValue(segment, out value) || TryFindTextKeyword(node, segment, out value);
    }

    /// <summary>Determines whether a segment names the <c>Keyword</c> item of a text block.</summary>
    /// <param name="node">The block.</param>
    /// <param name="segment">The canonical segment.</param>
    /// <returns>Whether the block is a <c>tEXt</c> block and the segment is the plain item name <c>Keyword</c>.</returns>
    internal static bool IsTextKeyword(MetadataNode node, string segment) =>
        node.Format == TextFormat && string.Equals(segment, KeywordItem, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets the key a write to a segment uses.</summary>
    /// <param name="node">The block that receives the entry.</param>
    /// <param name="segment">The canonical segment.</param>
    /// <param name="impliedFormat">The implied block format of the segment, or null.</param>
    /// <returns>The key to store the entry under.</returns>
    internal static string WriteKey(MetadataNode node, string segment, out string? impliedFormat)
    {
        impliedFormat = null;
        if (TryParseImplied(segment, out var format, out var inner))
        {
            impliedFormat = format;
            segment = inner;
        }

        if (segment.EndsWith(AnyIndex, StringComparison.Ordinal))
        {
            var name = segment[..^AnyIndex.Length];
            return TryFindFirst(node, name, out var existing, out _) ? existing : name;
        }

        var mapped = Map(node, segment);
        return node.Values.ContainsKey(mapped) || !node.Values.ContainsKey(segment) ? mapped : segment;
    }

    /// <summary>Answers the <c>Keyword</c> item of a text block with the keyword of its first entry.</summary>
    /// <param name="node">The block.</param>
    /// <param name="segment">The canonical segment.</param>
    /// <param name="value">The keyword.</param>
    /// <returns>Whether the segment is the keyword item and the block has an entry.</returns>
    private static bool TryFindTextKeyword(MetadataNode node, string segment, out object? value)
    {
        value = null;
        if (!IsTextKeyword(node, segment))
        {
            return false;
        }

        foreach (var key in node.Values.Keys)
        {
            if (key.StartsWith(StringPrefix, StringComparison.Ordinal) && key.EndsWith('}'))
            {
                value = key[StringPrefix.Length..^1];
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the first of the blocks of one name.</summary>
    /// <param name="node">The block.</param>
    /// <param name="name">The block name without index.</param>
    /// <param name="key">The stored key.</param>
    /// <param name="value">The entry.</param>
    /// <returns>Whether the block has at least one entry of the name.</returns>
    private static bool TryFindFirst(MetadataNode node, string name, out string key, out object? value)
    {
        key = name;
        return node.Values.TryGetValue(name, out value);
    }

    /// <summary>Maps the pointer tags of an image file directory to the names of the sub-blocks.</summary>
    /// <param name="segment">The canonical segment.</param>
    /// <returns>The block name, or the segment.</returns>
    private static string MapDirectory(string segment) => segment switch
    {
        "{ushort=34665}" => "exif",
        "{ushort=34853}" => "gps",
        "{ushort=33723}" => "iptc",
        "{ushort=700}" => "xmp",
        "{ushort=330}" => "thumb",
        _ => segment,
    };

    /// <summary>Maps an IPTC item name to its dataset number.</summary>
    /// <param name="segment">The canonical segment.</param>
    /// <returns>The <c>{ushort=n}</c> key, or the segment when it is not a known name.</returns>
    private static string MapIptc(string segment)
    {
        var name = segment.StartsWith(StringPrefix, StringComparison.Ordinal) && segment.EndsWith('}')
            ? segment[StringPrefix.Length..^1]
            : segment;
        return !name.StartsWith('{') && IptcNames.TryGetDataset(name, out var dataset) ? MetadataNode.ItemKey("ushort", dataset) : segment;
    }
}
