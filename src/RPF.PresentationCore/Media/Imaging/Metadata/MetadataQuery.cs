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

    /// <summary>The prefix of a hexadecimal identifier.</summary>
    private const string HexPrefix = "0x";

    /// <summary>The identifier type of string identifiers.</summary>
    private const string StringType = "str";

    /// <summary>The block names the JPEG container knows.</summary>
    private static readonly string[] JpegSchemas = ["app0", "app1", "app13", "com", "xmp", "ifd", "exif", "gps", "interop", "thumb", "irb", "8bimiptc", "iptc"];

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
            "tiff" => TiffSchemas,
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
    internal static bool TryResolve(MetadataNode start, List<string> segments, out object? value)
    {
        value = start;
        var node = start;
        for (var i = 0; i < segments.Count; i++)
        {
            if (!node.Values.TryGetValue(segments[i], out var next))
            {
                value = null;
                return false;
            }

            value = next;
            if (i < segments.Count - 1)
            {
                if (next is not MetadataNode child)
                {
                    value = null;
                    return false;
                }

                node = child;
            }
        }

        return segments.Count > 0;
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
