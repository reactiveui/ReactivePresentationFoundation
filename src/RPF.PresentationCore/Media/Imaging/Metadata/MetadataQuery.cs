// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media.Imaging;

/// <summary>Resolves WIC metadata query paths over a metadata block tree.</summary>
internal static class MetadataQuery
{
    /// <summary>The index suffix that addresses the first of several blocks of one name.</summary>
    private const string FirstIndex = "[0]";

    /// <summary>The suffix that selects any block of a repeated name.</summary>
    private const string AnyIndex = "[*]";

    /// <summary>The largest number of blocks of one name that a star index inspects.</summary>
    private const int MaxRepeatedBlocks = 4096;

    /// <summary>The prefix of a hexadecimal identifier.</summary>
    private const string HexPrefix = "0x";

    /// <summary>The identifier type of string identifiers.</summary>
    private const string StringType = "str";

    /// <summary>The block names the JPEG container knows.</summary>
    private static readonly string[] JpegSchemas = ["app0", "app1", "app13", "com", "xmp", "luminance", "chrominance", "ifd", "exif", "gps", "interop", "thumb", "irb", "8bimiptc", "iptc"];

    /// <summary>The block names the TIFF container knows.</summary>
    private static readonly string[] TiffSchemas = ["ifd", "xmp", "iptc", "exif", "gps", "interop", "thumb"];

    /// <summary>The block names the PNG container knows.</summary>
    private static readonly string[] PngSchemas = ["tEXt", "iTXt", "zTXt", "gAMA", "cHRM", "sRGB", "tIME", "bKGD", "hIST", "iCCP", "pHYs", "sPLT", "xmp"];

    /// <summary>The block names the GIF container knows.</summary>
    private static readonly string[] GifSchemas = ["logscrdesc", "appext", "commentext", "grctlext", "imgdesc", "plaintext"];

    /// <summary>Splits a query into canonical segments.</summary>
    /// <param name="query">The query, which starts with a slash.</param>
    /// <returns>The canonical segments, without empty segments.</returns>
    internal static List<string> Split(string query)
    {
        var segments = new List<string>();
        var start = 0;
        var depth = 0;
        for (var i = 0; i < query.Length; i++)
        {
            depth += BraceDelta(query[i], depth);
            if (query[i] != '/' || depth != 0)
            {
                continue;
            }

            AddSegment(segments, query, start, i);
            start = i + 1;
        }

        AddSegment(segments, query, start, query.Length);
        return segments;
    }

    /// <summary>Determines whether the first segment of a query names a block of the container.</summary>
    /// <param name="format">The container short name.</param>
    /// <param name="segment">The canonical first segment.</param>
    /// <returns>Whether the segment is a recognized block or item identifier.</returns>
    internal static bool IsRecognizedRoot(string format, string segment)
    {
        if (segment.StartsWith('{'))
        {
            return true;
        }

        var name = StripIndex(segment);
        var schemas = format switch
        {
            "jpg" => JpegSchemas,
            "tiff" or "wmphoto" => TiffSchemas,
            "png" => PngSchemas,
            "gif" => GifSchemas,
            _ => null,
        };
        return schemas is null || Array.Exists(schemas, candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Resolves a query to a value or a nested block.</summary>
    /// <param name="start">The block the query is relative to.</param>
    /// <param name="segments">The canonical segments.</param>
    /// <param name="value">The value or nested block.</param>
    /// <returns>Whether the query resolves to an entry.</returns>
    internal static bool TryResolve(MetadataNode start, List<string> segments, out object? value) => TryResolve(start, segments, out value, out _);

    /// <summary>Resolves a query to a value or a nested block and reports the stored keys it passed.</summary>
    /// <param name="start">The block the query is relative to.</param>
    /// <param name="segments">The canonical segments.</param>
    /// <param name="value">The value or nested block.</param>
    /// <param name="path">The stored keys of the resolved entry, which name aliases and indexes canonically.</param>
    /// <returns>Whether the query resolves to an entry.</returns>
    internal static bool TryResolve(MetadataNode start, List<string> segments, out object? value, out List<string> path)
    {
        path = [with(capacity: segments.Count)];
        value = start;
        if (segments.Count == 0)
        {
            return false;
        }

        return TryResolveFrom(start, segments, 0, path, out value);
    }

    /// <summary>Names an entry for enumeration: blocks as <c>/name</c>, items as their bracketed identifier.</summary>
    /// <param name="key">The entry key.</param>
    /// <returns>The query-relative name.</returns>
    internal static string EntryName(string key) => key.StartsWith('{') ? key : $"/{key}";

    /// <summary>Normalizes a segment: numeric identifiers to decimal, <c>[0]</c> indexes removed.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The canonical segment.</returns>
    private static string Canonicalize(string segment)
    {
        if (!segment.StartsWith('{') || !segment.EndsWith('}'))
        {
            segment = MovePrefixIndex(segment);
            return segment.EndsWith(FirstIndex, StringComparison.Ordinal) ? segment[..^FirstIndex.Length] : segment;
        }

        var inner = segment[1..^1];
        var separator = inner.IndexOf('=');
        if (separator <= 0)
        {
            return segment;
        }

        var type = inner[..separator].ToLowerInvariant();
        var text = inner[(separator + 1)..];
        if (type is StringType or "wstr")
        {
            return MetadataNode.StringKey(text);
        }

        return TryParseNumber(text, out var number) ? MetadataNode.ItemKey(type, number) : segment;
    }

    /// <summary>Rewrites the documented index prefix <c>[n]name</c> to the stored suffix form <c>name[n]</c>.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The segment with the index moved behind the name, or the segment itself when it has no index prefix.</returns>
    private static string MovePrefixIndex(string segment)
    {
        var close = segment.StartsWith('[') ? segment.IndexOf(']') : -1;
        return close < 0 ? segment : string.Concat(segment.AsSpan(close + 1), segment.AsSpan(0, close + 1));
    }

    /// <summary>Resolves the segments from an index of the list onwards inside a block.</summary>
    /// <param name="node">The block that owns the segment at the index.</param>
    /// <param name="segments">The canonical segments.</param>
    /// <param name="index">The index of the segment to resolve in the block.</param>
    /// <param name="path">The stored keys passed so far.</param>
    /// <param name="value">The resolved entry.</param>
    /// <returns>Whether the remaining segments resolve.</returns>
    private static bool TryResolveFrom(MetadataNode node, List<string> segments, int index, List<string> path, out object? value)
    {
        var segment = segments[index];
        var isLast = index == segments.Count - 1;
        if (segment.EndsWith(AnyIndex, StringComparison.Ordinal))
        {
            return TryResolveAny(node, segments, index, path, out value);
        }

        value = null;
        if (!MetadataKeys.TryFind(node, segment, out var key, out var entry))
        {
            return false;
        }

        path.Add(key);
        value = entry;
        if (isLast)
        {
            return true;
        }

        if (entry is MetadataNode child && TryResolveFrom(child, segments, index + 1, path, out value))
        {
            return true;
        }

        path.RemoveAt(path.Count - 1);
        value = null;
        return false;
    }

    /// <summary>Resolves a segment of the form <c>name[*]</c>, which selects the first block of the name that holds the rest of the query.</summary>
    /// <param name="node">The block that owns the segment.</param>
    /// <param name="segments">The canonical segments.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="path">The stored keys passed so far.</param>
    /// <param name="value">The resolved entry.</param>
    /// <returns>Whether a block resolves the remaining segments.</returns>
    private static bool TryResolveAny(MetadataNode node, List<string> segments, int index, List<string> path, out object? value)
    {
        var name = segments[index][..^AnyIndex.Length];
        for (var position = 0; position < MaxRepeatedBlocks; position++)
        {
            var key = position == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}[{position}]");
            if (!node.Values.TryGetValue(key, out var entry))
            {
                value = null;
                return false;
            }

            path.Add(key);
            if (index == segments.Count - 1)
            {
                value = entry;
                return true;
            }

            if (entry is MetadataNode child && TryResolveFrom(child, segments, index + 1, path, out value))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        value = null;
        return false;
    }

    /// <summary>Parses a decimal or <c>0x</c> hexadecimal identifier.</summary>
    /// <param name="text">The identifier text.</param>
    /// <param name="number">The value.</param>
    /// <returns>Whether the text is a number.</returns>
    private static bool TryParseNumber(string text, out long number)
    {
        return text.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase)
            ? long.TryParse(text.AsSpan(HexPrefix.Length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number)
            : long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>Gets the change of the brace depth caused by a character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="depth">The current depth.</param>
    /// <returns>One for an opening brace, minus one for a closing brace at a positive depth, otherwise zero.</returns>
    private static int BraceDelta(char character, int depth)
    {
        if (character == '{')
        {
            return 1;
        }

        return character == '}' && depth > 0 ? -1 : 0;
    }

    /// <summary>Adds a canonical segment when it is not empty.</summary>
    /// <param name="segments">The segment list.</param>
    /// <param name="query">The query.</param>
    /// <param name="start">The segment start.</param>
    /// <param name="end">The segment end.</param>
    private static void AddSegment(List<string> segments, string query, int start, int end)
    {
        if (end <= start)
        {
            return;
        }

        segments.Add(Canonicalize(query[start..end]));
    }

    /// <summary>Removes a trailing <c>[n]</c> index from a block name.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The block name.</returns>
    private static string StripIndex(string segment)
    {
        var bracket = segment.IndexOf('[');
        return bracket < 0 ? segment : segment[..bracket];
    }
}
