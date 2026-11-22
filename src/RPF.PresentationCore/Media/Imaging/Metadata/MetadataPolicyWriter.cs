// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Writes and removes the <c>System.*</c> photo property policies through the ordered path lists of each container.</summary>
internal static class MetadataPolicyWriter
{
    /// <summary>The EXIF date and time format.</summary>
    private const string ExifDateFormat = "yyyy:MM:dd HH:mm:ss";

    /// <summary>The XMP date and time format.</summary>
    private const string XmpDateFormat = "yyyy-MM-ddTHH:mm:ss";

    /// <summary>The IPTC date format.</summary>
    private const string IptcDateFormat = "yyyyMMdd";

    /// <summary>The round-trip format of a PNG creation time, an RFC 1123 date in GMT.</summary>
    private const string PngDateFormat = "R";

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The highest star rating.</summary>
    private const int MaxRating = 5;

    /// <summary>The highest rating percentage.</summary>
    private const int MaxPercent = 99;

    /// <summary>Writes a policy value to every write path of the policy.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="NotSupportedException">The policy does not exist for the container.</exception>
    /// <exception cref="ArgumentException">The value has the wrong type for the policy.</exception>
    internal static void Write(MetadataNode root, string format, string policy, object value)
    {
        var paths = MetadataPolicyPaths.Get(format, policy, MetadataPolicyPaths.Write);
        if (paths.Length == 0)
        {
            throw new NotSupportedException("The metadata policy is not supported for this container.");
        }

        var converted = new object[paths.Length];
        for (var i = 0; i < paths.Length; i++)
        {
            converted[i] = ConvertValue(policy, paths[i], value);
        }

        for (var i = 0; i < paths.Length; i++)
        {
            MetadataWriter.Set(root, format, true, paths[i], converted[i]);
        }
    }

    /// <summary>Removes a policy from every remove path of the policy.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <exception cref="NotSupportedException">The policy does not exist for the container.</exception>
    internal static void Remove(MetadataNode root, string format, string policy)
    {
        var paths = MetadataPolicyPaths.Get(format, policy, MetadataPolicyPaths.Remove);
        if (paths.Length == 0)
        {
            throw new NotSupportedException("The metadata policy is not supported for this container.");
        }

        foreach (var path in paths)
        {
            MetadataWriter.Remove(root, path);
        }
    }

    /// <summary>Converts a policy value to the value a path stores.</summary>
    /// <param name="policy">The policy name.</param>
    /// <param name="path">The path.</param>
    /// <param name="value">The policy value.</param>
    /// <returns>The stored value.</returns>
    private static object ConvertValue(string policy, string path, object value) => policy switch
    {
        MetadataPolicy.Author or MetadataPolicy.Keywords => ConvertList(path, ToList(value)),
        MetadataPolicy.DateTaken => ToDate(path, value),
        MetadataPolicy.Rating => ConvertRating(path, ToRating(value, MaxRating)),
        MetadataPolicy.RatingPercent => ConvertRating(path, ToRating(value, MaxPercent)),
        _ => ConvertText(path, ToText(value)),
    };

    /// <summary>Converts text to the value a path stores.</summary>
    /// <param name="path">The path.</param>
    /// <param name="text">The text.</param>
    /// <returns>UTF-16 bytes for the Windows XP tags, otherwise the text.</returns>
    private static object ConvertText(string path, string text) => MetadataPolicyPaths.IsUtf16Tag(path) ? Encoding.Unicode.GetBytes($"{text}\0") : text;

    /// <summary>Converts a list to the value a path stores.</summary>
    /// <param name="path">The path.</param>
    /// <param name="items">The items.</param>
    /// <returns>An array for XMP arrays and IPTC items, UTF-16 bytes for the Windows XP tags, otherwise the items joined with semicolons.</returns>
    private static object ConvertList(string path, string[] items)
    {
        if (MetadataPolicyPaths.IsListPath(path))
        {
            return items.Clone();
        }

        var joined = string.Join(';', items);
        return MetadataPolicyPaths.IsUtf16Tag(path) ? Encoding.Unicode.GetBytes($"{joined}\0") : joined;
    }

    /// <summary>Converts a rating to the value a path stores.</summary>
    /// <param name="path">The path.</param>
    /// <param name="rating">The rating.</param>
    /// <returns>A ushort for tags, otherwise the decimal text.</returns>
    private static object ConvertRating(string path, int rating) =>
        path.EndsWith('}') ? (ushort)rating : rating.ToString(CultureInfo.InvariantCulture);

    /// <summary>Converts a file time to the text of its date a path stores.</summary>
    /// <param name="path">The path.</param>
    /// <param name="value">A <see cref="FILETIME"/>.</param>
    /// <returns>The IPTC, XMP, PNG or EXIF date text.</returns>
    private static string ToDate(string path, object value)
    {
        if (value is not FILETIME time)
        {
            throw new ArgumentException("The policy requires a FILETIME value.");
        }

        var ticks = ((long)time.dwHighDateTime << (sizeof(int) * BitsPerByte)) + (uint)time.dwLowDateTime;
        var local = DateTime.FromFileTime(ticks);
        var date = path.Contains("tEXt", StringComparison.Ordinal) ? local.ToUniversalTime() : local;
        return date.ToString(DateFormat(path), CultureInfo.InvariantCulture);
    }

    /// <summary>Gets the date format a path stores.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The format.</returns>
    private static string DateFormat(string path)
    {
        if (path.Contains("tEXt", StringComparison.Ordinal))
        {
            return PngDateFormat;
        }

        if (path.Contains("iptc", StringComparison.Ordinal))
        {
            return IptcDateFormat;
        }

        return path.Contains("xmp", StringComparison.Ordinal) ? XmpDateFormat : ExifDateFormat;
    }

    /// <summary>Converts a policy value to text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string ToText(object value) =>
        value as string ?? throw new ArgumentException("The policy requires a string value.");

    /// <summary>Converts a policy value to a list of strings.</summary>
    /// <param name="value">A string array or a single string.</param>
    /// <returns>The strings.</returns>
    private static string[] ToList(object value) => value switch
    {
        string[] many => many,
        string single => [single],
        _ => throw new ArgumentException("The policy requires a string array value."),
    };

    /// <summary>Converts a policy value to a rating.</summary>
    /// <param name="value">A byte, ushort or uint.</param>
    /// <param name="max">The highest rating.</param>
    /// <returns>The rating from zero to the maximum.</returns>
    private static int ToRating(object value, int max) => value switch
    {
        byte small => Math.Min(small, max),
        ushort medium => Math.Min(medium, max),
        uint large => (int)Math.Min(large, (uint)max),
        _ => throw new ArgumentException("The policy requires a byte, ushort or uint value."),
    };
}
