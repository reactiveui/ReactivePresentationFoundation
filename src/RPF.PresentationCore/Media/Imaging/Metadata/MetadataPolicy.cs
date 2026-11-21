// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Maps the <c>System.*</c> photo property policies to the metadata paths of each container.</summary>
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

    /// <summary>The policy of the rating.</summary>
    internal const string Rating = "System.SimpleRating";

    /// <summary>The policy of the subject.</summary>
    internal const string Subject = "System.Subject";

    /// <summary>The policy of the title.</summary>
    internal const string Title = "System.Title";

    /// <summary>The shift that moves the high half of a file time into the low half.</summary>
    private const int HighWordShift = 32;

    /// <summary>The tag path suffix of the rating percentage.</summary>
    private const string PercentTag = "{ushort=18249}";

    /// <summary>The EXIF date and time format.</summary>
    private const string ExifDateFormat = "yyyy:MM:dd HH:mm:ss";

    /// <summary>The XMP path of the rating.</summary>
    private const string XmpRating = "xmp:Rating";

    /// <summary>The number of bytes of the character code prefix of an EXIF user comment.</summary>
    private const int CharacterCodeSize = 8;

    /// <summary>The highest star rating.</summary>
    private const int MaxRating = 5;

    /// <summary>The lowest percentage of each star rating from one to five stars.</summary>
    private static readonly byte[] PercentLimits = [0x01, 0x0D, 0x26, 0x3F, 0x58];

    /// <summary>Determines whether a name is a policy name.</summary>
    /// <param name="query">The query.</param>
    /// <returns>Whether the query starts with <c>System.</c>.</returns>
    internal static bool IsPolicy(string query) => query.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>Reads a policy from the metadata of a container.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The policy value, or null when no source holds a value.</returns>
    /// <exception cref="NotSupportedException">The policy does not exist for the container.</exception>
    internal static object? Read(MetadataNode root, string format, string policy)
    {
        var sources = GetSources(format, policy);
        if (sources.Length == 0)
        {
            throw new NotSupportedException("The metadata policy is not supported for this container.");
        }

        foreach (var source in sources)
        {
            if (!MetadataQuery.TryResolve(root, MetadataQuery.Split(source), out var value) || value is null)
            {
                continue;
            }

            var converted = ConvertValue(policy, source, value);
            if (converted is not null)
            {
                return converted;
            }
        }

        return null;
    }

    /// <summary>Gets the ordered query paths a policy reads for a container.</summary>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The paths, or an empty array when the policy does not exist for the container.</returns>
    internal static string[] GetSources(string format, string policy) => format switch
    {
        "jpg" => ExifSources("/app1/ifd", "/xmp", "/app13/irb/8bimiptc/iptc", "/com/TextEntry", policy),
        "tiff" => ExifSources("/ifd", "/ifd/xmp", "/ifd/iptc", null, policy),
        "png" => PngSources(policy),
        _ => [],
    };

    /// <summary>Gets the paths of a JPEG or TIFF container.</summary>
    /// <param name="ifd">The path of the primary directory.</param>
    /// <param name="xmp">The path of the XMP block.</param>
    /// <param name="iptc">The path of the IPTC block.</param>
    /// <param name="comment">The path of the container comment, or null.</param>
    /// <param name="policy">The policy name.</param>
    /// <returns>The paths.</returns>
    private static string[] ExifSources(string ifd, string xmp, string iptc, string? comment, string policy) => policy switch
    {
        Title => [$"{xmp}/dc:title", $"{ifd}/{{ushort=40091}}", $"{iptc}/{{ushort=5}}", $"{ifd}/{{ushort=270}}"],
        Subject => [$"{ifd}/{{ushort=40095}}"],
        Comment => comment is null
            ? [$"{ifd}/{{ushort=40092}}", $"{xmp}/exif:UserComment", $"{ifd}/exif/{{ushort=37510}}"]
            : [$"{ifd}/{{ushort=40092}}", $"{xmp}/exif:UserComment", $"{ifd}/exif/{{ushort=37510}}", comment],
        Author => [$"{ifd}/{{ushort=40093}}", $"{xmp}/dc:creator", $"{ifd}/{{ushort=315}}", $"{iptc}/{{ushort=80}}"],
        Keywords => [$"{ifd}/{{ushort=40094}}", $"{xmp}/dc:subject", $"{iptc}/{{ushort=25}}"],
        Copyright => [$"{ifd}/{{ushort=33432}}", $"{xmp}/dc:rights", $"{iptc}/{{ushort=116}}"],
        ApplicationName => [$"{ifd}/{{ushort=305}}", $"{xmp}/xmp:CreatorTool"],
        CameraManufacturer => [$"{ifd}/{{ushort=271}}", $"{xmp}/tiff:Make"],
        CameraModel => [$"{ifd}/{{ushort=272}}", $"{xmp}/tiff:Model"],
        DateTaken => [$"{ifd}/exif/{{ushort=36867}}", $"{ifd}/exif/{{ushort=36868}}", $"{xmp}/exif:DateTimeOriginal", $"{xmp}/xmp:CreateDate"],
        Rating => [$"{ifd}/{{ushort=18246}}", $"{ifd}/{{ushort=18249}}", $"{xmp}/{XmpRating}"],
        _ => [],
    };

    /// <summary>Gets the paths of a PNG container.</summary>
    /// <param name="policy">The policy name.</param>
    /// <returns>The paths.</returns>
    private static string[] PngSources(string policy) => policy switch
    {
        Title => ["/tEXt/{str=Title}", "/xmp/dc:title"],
        Comment => ["/tEXt/{str=Comment}", "/xmp/exif:UserComment"],
        Author => ["/tEXt/{str=Author}", "/xmp/dc:creator"],
        Keywords => ["/tEXt/{str=Keywords}", "/xmp/dc:subject"],
        Copyright => ["/tEXt/{str=Copyright}", "/xmp/dc:rights"],
        ApplicationName => ["/tEXt/{str=Software}", "/xmp/xmp:CreatorTool"],
        CameraManufacturer => ["/xmp/tiff:Make"],
        CameraModel => ["/xmp/tiff:Model"],
        DateTaken => ["/xmp/exif:DateTimeOriginal", "/xmp/xmp:CreateDate"],
        Rating => [$"/xmp/{XmpRating}"],
        _ => [],
    };

    /// <summary>Converts a stored value to the type the policy returns.</summary>
    /// <param name="policy">The policy name.</param>
    /// <param name="source">The path the value came from.</param>
    /// <param name="value">The stored value.</param>
    /// <returns>The converted value, or null when the value cannot be converted.</returns>
    private static object? ConvertValue(string policy, string source, object value) => policy switch
    {
        Author or Keywords => ToList(value),
        DateTaken => ToFileTime(value),
        Rating => ToRating(source, value),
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
        string text => NullIfEmpty(text) is null ? null : [text],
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

    /// <summary>Converts an EXIF or XMP date to a Windows file time.</summary>
    /// <param name="value">The stored value.</param>
    /// <returns>The file time, or null when the value is not a date.</returns>
    private static FILETIME? ToFileTime(object value)
    {
        if (value is not string text)
        {
            return null;
        }

        DateTime date;
        if (!DateTime.TryParseExact(text.Trim('\0', ' '), ExifDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            && !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeLocal, out date))
        {
            return null;
        }

        var ticks = date.ToFileTime();
        return new FILETIME { dwLowDateTime = unchecked((int)ticks), dwHighDateTime = unchecked((int)(ticks >> HighWordShift)) };
    }

    /// <summary>Converts a stored rating to the star rating 0 to 5.</summary>
    /// <param name="source">The path the value came from.</param>
    /// <param name="value">The stored value.</param>
    /// <returns>The rating, or null when the value is not a rating.</returns>
    private static object? ToRating(string source, object value)
    {
        if (value is ushort number)
        {
            return source.EndsWith(PercentTag, StringComparison.Ordinal) ? PercentToStars(number) : (ushort)Math.Min((int)number, MaxRating);
        }

        return value is string text && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? (ushort)Math.Clamp(parsed, 0, MaxRating)
            : null;
    }

    /// <summary>Maps the Windows rating percentage to one to five stars.</summary>
    /// <param name="percent">The percentage.</param>
    /// <returns>The star rating.</returns>
    private static ushort PercentToStars(ushort percent)
    {
        ushort stars = 0;
        foreach (var limit in PercentLimits)
        {
            if (percent >= limit)
            {
                stars++;
            }
        }

        return stars;
    }

    /// <summary>Converts an empty string to null.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The string, or null when empty.</returns>
    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;
}
