// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the <c>System.*</c> photo property policies through the ordered path lists of each container.</summary>
internal static class MetadataPolicy
{
    /// <summary>The prefix of every policy name.</summary>
    internal const string Prefix = "System.";

    /// <summary>The policy of the application name.</summary>
    internal const string ApplicationName = "System.ApplicationName";

    /// <summary>The policy of the authors.</summary>
    internal const string Author = "System.Author";

    /// <summary>The policy of the camera manufacturer.</summary>
    internal const string CameraManufacturer = "System.Photo.CameraManufacturer";

    /// <summary>The policy of the camera model.</summary>
    internal const string CameraModel = "System.Photo.CameraModel";

    /// <summary>The policy of the comment.</summary>
    internal const string Comment = "System.Comment";

    /// <summary>The policy of the copyright.</summary>
    internal const string Copyright = "System.Copyright";

    /// <summary>The policy of the capture date.</summary>
    internal const string DateTaken = "System.Photo.DateTaken";

    /// <summary>The policy of the keywords.</summary>
    internal const string Keywords = "System.Keywords";

    /// <summary>The policy of the rating from 0 to 99.</summary>
    internal const string RatingPercent = "System.Rating";

    /// <summary>The policy of the rating from 0 to 5.</summary>
    internal const string Rating = "System.SimpleRating";

    /// <summary>The policy of the subject.</summary>
    internal const string Subject = "System.Subject";

    /// <summary>The policy of the title.</summary>
    internal const string Title = "System.Title";

    /// <summary>The shift that moves the high half of a file time into the low half.</summary>
    private const int HighWordShift = 32;

    /// <summary>The EXIF date and time format.</summary>
    private const string ExifDateFormat = "yyyy:MM:dd HH:mm:ss";

    /// <summary>The IPTC date format.</summary>
    private const string IptcDateFormat = "yyyyMMdd";

    /// <summary>The number of bytes of the character code prefix of an EXIF user comment.</summary>
    private const int CharacterCodeSize = 8;

    /// <summary>The highest star rating.</summary>
    private const int MaxRating = 5;

    /// <summary>The highest rating percentage.</summary>
    private const int MaxPercent = 99;

    /// <summary>Determines whether a name is a policy name.</summary>
    /// <param name="query">The query.</param>
    /// <returns>Whether the query starts with <c>System.</c>.</returns>
    internal static bool IsPolicy(string query) => query.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>Reads a policy from the metadata of a container.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The policy value, or null when no path holds a value.</returns>
    /// <exception cref="NotSupportedException">The policy does not exist for the container.</exception>
    internal static object? Read(MetadataNode root, string format, string policy)
    {
        var paths = GetSources(format, policy);
        if (paths.Length == 0)
        {
            return format == "png" && GetSources("jpg", policy).Length > 0
                ? null
                : throw new NotSupportedException("The metadata policy is not supported for this container.");
        }

        return policy == Keywords ? MergeKeywords(root, paths) : ReadFirst(root, paths, policy);
    }

    /// <summary>Gets the ordered query paths a policy reads for a container.</summary>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The paths, or an empty array when the policy does not exist for the container.</returns>
    internal static string[] GetSources(string format, string policy) => MetadataPolicyPaths.Get(format, policy, MetadataPolicyPaths.Read);

    /// <summary>Reads the first path that holds a usable value.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="paths">The read paths in order.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The converted value, or null.</returns>
    private static object? ReadFirst(MetadataNode root, string[] paths, string policy)
    {
        foreach (var path in paths)
        {
            if (!MetadataQuery.TryResolve(root, MetadataQuery.Split(path), out var value) || value is null)
            {
                continue;
            }

            var converted = ConvertValue(policy, value);
            if (converted is not null)
            {
                return converted;
            }
        }

        return null;
    }

    /// <summary>Merges the keywords of every path, in path order, without repeats.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="paths">The read paths in order.</param>
    /// <returns>The keywords, or null when no path holds one.</returns>
    private static string[]? MergeKeywords(MetadataNode root, string[] paths)
    {
        var merged = new List<string>();
        foreach (var path in paths)
        {
            if (!MetadataQuery.TryResolve(root, MetadataQuery.Split(path), out var value) || value is null || ToList(value) is not { } items)
            {
                continue;
            }

            foreach (var item in items)
            {
                if (!merged.Contains(item))
                {
                    merged.Add(item);
                }
            }
        }

        return merged.Count == 0 ? null : [.. merged];
    }

    /// <summary>Converts a stored value to the type the policy returns.</summary>
    /// <param name="policy">The policy name.</param>
    /// <param name="value">The stored value.</param>
    /// <returns>The converted value, or null when the value cannot be converted.</returns>
    private static object? ConvertValue(string policy, object value) => policy switch
    {
        Author => ToList(value),
        DateTaken => ToFileTime(value),
        Rating => ToRating(value, MaxRating),
        RatingPercent => ToRating(value, MaxPercent),
        _ => ToText(value),
    };

    /// <summary>Converts a stored value to a string.</summary>
    /// <param name="value">The stored value.</param>
    /// <returns>The string, or null when the value has no text.</returns>
    private static string? ToText(object value) => value switch
    {
        string text => NullIfEmpty(text),
        byte[] bytes => NullIfEmpty(Encoding.Unicode.GetString(bytes).TrimEnd((char)0)),
        BitmapMetadataBlob blob => DecodeUserComment(blob.InternalGetBlobValue()),
        string[] many => many.Length == 0 ? null : NullIfEmpty(many[0]),
        MetadataNode node => FirstText(node),
        _ => null,
    };

    /// <summary>Converts a stored value to a list of strings.</summary>
    /// <param name="value">The stored value.</param>
    /// <returns>The strings, or null when the value has none.</returns>
    private static string[]? ToList(object value) => value switch
    {
        string[] many => many.Length == 0 ? null : many,
        byte[] bytes => Split(Encoding.Unicode.GetString(bytes).TrimEnd((char)0)),
        string text => Split(text),
        MetadataNode node => node.Format == "xmpalt" ? SingleOrNull(FirstText(node)) : CollectText(node),
        _ => null,
    };

    /// <summary>Splits a semicolon-separated list.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The non-empty parts, or null when there are none.</returns>
    private static string[]? Split(string text)
    {
        var parts = text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0 ? null : parts;
    }

    /// <summary>Wraps a string in an array.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The array, or null when the string is null.</returns>
    private static string[]? SingleOrNull(string? text) => text is null ? null : [text];

    /// <summary>Gets the text of the first item of an array block.</summary>
    /// <param name="node">The array block.</param>
    /// <returns>The text, or null.</returns>
    private static string? FirstText(MetadataNode node)
    {
        if (node.Values.TryGetValue("x-default", out var preferred) && preferred is string defaultText)
        {
            return NullIfEmpty(defaultText);
        }

        foreach (var item in node.Values.Values)
        {
            if (item is string text)
            {
                return NullIfEmpty(text);
            }
        }

        return null;
    }

    /// <summary>Gets the text items of an array block in order.</summary>
    /// <param name="node">The array block.</param>
    /// <returns>The strings, or null when there are none.</returns>
    private static string[]? CollectText(MetadataNode node)
    {
        var result = new List<string>();
        foreach (var item in node.Values.Values)
        {
            if (item is string text && text.Length > 0)
            {
                result.Add(text);
            }
        }

        return result.Count == 0 ? null : [.. result];
    }

    /// <summary>Decodes an EXIF user comment, which starts with an eight-byte character code.</summary>
    /// <param name="bytes">The comment bytes.</param>
    /// <returns>The text, or null when empty.</returns>
    private static string? DecodeUserComment(byte[] bytes)
    {
        if (bytes.Length <= CharacterCodeSize)
        {
            return null;
        }

        var body = bytes.AsSpan(CharacterCodeSize);
        var unicode = bytes.AsSpan(0, CharacterCodeSize).StartsWith("UNICODE"u8);
        return NullIfEmpty((unicode ? Encoding.BigEndianUnicode.GetString(body) : Encoding.UTF8.GetString(body)).TrimEnd('\0'));
    }

    /// <summary>Converts an EXIF, IPTC, XMP or PNG date to a Windows file time.</summary>
    /// <param name="value">The stored value.</param>
    /// <returns>The file time, or null when the value is not a date.</returns>
    private static FILETIME? ToFileTime(object value)
    {
        if (value is not string text)
        {
            return null;
        }

        DateTime date;
        var trimmed = text.Trim('\0', ' ');
        if (!DateTime.TryParseExact(trimmed, [ExifDateFormat, IptcDateFormat], CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            && !DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out date))
        {
            return null;
        }

        var ticks = date.ToFileTime();
        return new FILETIME { dwLowDateTime = unchecked((int)ticks), dwHighDateTime = unchecked((int)(ticks >> HighWordShift)) };
    }

    /// <summary>Converts a stored rating to an unsigned 32-bit value.</summary>
    /// <param name="value">The stored value.</param>
    /// <param name="max">The highest rating.</param>
    /// <returns>The rating, or null when the value is not a rating.</returns>
    private static uint? ToRating(object value, int max)
    {
        var number = value switch
        {
            byte small => small,
            ushort medium => medium,
            uint large => (long)large,
            string text when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => -1L,
        };
        return number < 0 ? null : (uint)Math.Min(number, max);
    }

    /// <summary>Converts an empty string to null.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The string, or null when empty.</returns>
    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;
}
