// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Writes the <c>System.*</c> photo property policies to the metadata paths of each container.</summary>
internal static class MetadataPolicyWriter
{
    /// <summary>The EXIF date and time format.</summary>
    private const string ExifDateFormat = "yyyy:MM:dd HH:mm:ss";

    /// <summary>The XMP date and time format.</summary>
    private const string XmpDateFormat = "yyyy-MM-ddTHH:mm:ss";

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The highest star rating.</summary>
    private const int MaxRating = 5;

    /// <summary>The XMP block name.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>The tag of the Windows XP title.</summary>
    private const int XpTitle = 0x9C9B;

    /// <summary>The tag of the Windows XP comment.</summary>
    private const int XpComment = 0x9C9C;

    /// <summary>The tag of the Windows XP author.</summary>
    private const int XpAuthor = 0x9C9D;

    /// <summary>The tag of the Windows XP keywords.</summary>
    private const int XpKeywords = 0x9C9E;

    /// <summary>The tag of the Windows XP subject.</summary>
    private const int XpSubject = 0x9C9F;

    /// <summary>The tag of the copyright notice.</summary>
    private const int CopyrightTag = 0x8298;

    /// <summary>The tag of the software name.</summary>
    private const int SoftwareTag = 0x0131;

    /// <summary>The tag of the camera manufacturer.</summary>
    private const int MakeTag = 0x010F;

    /// <summary>The tag of the camera model.</summary>
    private const int ModelTag = 0x0110;

    /// <summary>The tag of the original capture time.</summary>
    private const int DateTimeOriginalTag = 0x9003;

    /// <summary>The tag of the star rating.</summary>
    private const int RatingTag = 0x4746;

    /// <summary>The tag of the rating percentage.</summary>
    private const int RatingPercentTag = 0x4749;

    /// <summary>The Windows rating percentages of zero to five stars.</summary>
    private static readonly byte[] StarPercentages = [0x00, 0x01, 0x19, 0x32, 0x4B, 0x63];

    /// <summary>The tags of the EXIF text policies and whether the value is a list.</summary>
    private static readonly Dictionary<string, (int Tag, bool IsUtf16, bool IsList)> ExifText = new(StringComparer.Ordinal)
    {
        [MetadataPolicy.Title] = (XpTitle, true, false),
        [MetadataPolicy.Subject] = (XpSubject, true, false),
        [MetadataPolicy.Comment] = (XpComment, true, false),
        [MetadataPolicy.Author] = (XpAuthor, true, true),
        [MetadataPolicy.Keywords] = (XpKeywords, true, true),
        [MetadataPolicy.Copyright] = (CopyrightTag, false, false),
        [MetadataPolicy.ApplicationName] = (SoftwareTag, false, false),
        [MetadataPolicy.CameraManufacturer] = (MakeTag, false, false),
        [MetadataPolicy.CameraModel] = (ModelTag, false, false),
    };

    /// <summary>The PNG text keyword and XMP fallback path of each text policy.</summary>
    private static readonly Dictionary<string, (string Keyword, string XmpPath)> PngText = new(StringComparer.Ordinal)
    {
        [MetadataPolicy.Title] = ("Title", "/xmp/dc:title/x-default"),
        [MetadataPolicy.Comment] = ("Comment", "/xmp/exif:UserComment"),
        [MetadataPolicy.Copyright] = ("Copyright", "/xmp/dc:rights/x-default"),
        [MetadataPolicy.ApplicationName] = ("Software", "/xmp/xmp:CreatorTool"),
    };

    /// <summary>The XMP property and array format of each PNG list policy.</summary>
    private static readonly Dictionary<string, (string Property, string Format)> PngLists = new(StringComparer.Ordinal)
    {
        [MetadataPolicy.Author] = ("dc:creator", "xmpseq"),
        [MetadataPolicy.Keywords] = ("dc:subject", "xmpbag"),
    };

    /// <summary>The XMP path of each single-valued PNG policy that has no text chunk.</summary>
    private static readonly Dictionary<string, string> PngXmp = new(StringComparer.Ordinal)
    {
        [MetadataPolicy.CameraManufacturer] = "/xmp/tiff:Make",
        [MetadataPolicy.CameraModel] = "/xmp/tiff:Model",
    };

    /// <summary>Writes a policy value.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="policy">The policy name.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="NotSupportedException">The policy does not exist for the container.</exception>
    /// <exception cref="ArgumentException">The value has the wrong type for the policy.</exception>
    internal static void Write(MetadataNode root, string format, string policy, object value)
    {
        if (MetadataPolicy.GetSources(format, policy).Length == 0)
        {
            throw new NotSupportedException("The metadata policy is not supported for this container.");
        }

        if (format == "png")
        {
            WritePng(root, policy, value);
            return;
        }

        var ifd = format == "jpg" ? "/app1/ifd" : "/ifd";
        if (ExifText.TryGetValue(policy, out var target))
        {
            SetTag(root, format, ifd, target.Tag, EncodeText(value, target.IsUtf16, target.IsList));
        }
        else if (policy == MetadataPolicy.DateTaken)
        {
            SetTag(root, format, $"{ifd}/exif", DateTimeOriginalTag, ToDate(value, ExifDateFormat));
        }
        else
        {
            var rating = ToRating(value);
            SetTag(root, format, ifd, RatingTag, (ushort)rating);
            SetTag(root, format, ifd, RatingPercentTag, (ushort)StarPercentages[rating]);
        }
    }

    /// <summary>Writes a policy of a PNG container.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="policy">The policy name.</param>
    /// <param name="value">The value.</param>
    private static void WritePng(MetadataNode root, string policy, object value)
    {
        if (PngLists.TryGetValue(policy, out var list))
        {
            SetXmpArray(root, list.Property, list.Format, ToList(value));
        }
        else if (PngXmp.TryGetValue(policy, out var path))
        {
            Set(root, path, ToText(value));
        }
        else if (policy == MetadataPolicy.DateTaken)
        {
            Set(root, "/xmp/exif:DateTimeOriginal", ToDate(value, XmpDateFormat));
        }
        else if (policy == MetadataPolicy.Rating)
        {
            Set(root, "/xmp/xmp:Rating", ToRating(value).ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            WritePngText(root, PngText[policy], ToText(value));
        }
    }

    /// <summary>Writes a text policy of a PNG container to a text chunk, or to XMP when the text is not Latin-1.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="target">The keyword and the XMP fallback path.</param>
    /// <param name="text">The text.</param>
    private static void WritePngText(MetadataNode root, (string Keyword, string XmpPath) target, string text)
    {
        var path = IsLatin(text) ? $"/tEXt/{{str={target.Keyword}}}" : target.XmpPath;
        Set(root, path, text);
    }

    /// <summary>Stores a list of strings as an XMP array.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="property">The XMP property.</param>
    /// <param name="format">The array format.</param>
    /// <param name="items">The items.</param>
    private static void SetXmpArray(MetadataNode root, string property, string format, string[] items)
    {
        var array = new MetadataNode { Format = format };
        for (var i = 0; i < items.Length; i++)
        {
            array.Values.Add(MetadataNode.ItemKey("ulong", i), items[i]);
        }

        if (root.Values.GetValueOrDefault(XmpBlock) is not MetadataNode xmp)
        {
            xmp = new MetadataNode { Format = XmpBlock };
            root.Values[XmpBlock] = xmp;
        }

        xmp.Values[property] = array;
    }

    /// <summary>Stores a value at a path of a PNG container block.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="path">The path.</param>
    /// <param name="value">The value.</param>
    private static void Set(MetadataNode root, string path, object value) => MetadataWriter.Set(root, "png", true, path, value);

    /// <summary>Stores a directory tag.</summary>
    /// <param name="root">The container block.</param>
    /// <param name="format">The container short name.</param>
    /// <param name="directory">The path of the directory.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="value">The value.</param>
    private static void SetTag(MetadataNode root, string format, string directory, int tag, object value) =>
        MetadataWriter.Set(root, format, true, $"{directory}/{MetadataNode.ItemKey("ushort", tag)}", value);

    /// <summary>Encodes a text policy value as the stored field value.</summary>
    /// <param name="value">The policy value.</param>
    /// <param name="utf16">Whether the field holds null-terminated UTF-16 bytes, as the Windows XP tags do.</param>
    /// <param name="list">Whether the policy value is a list joined with semicolons.</param>
    /// <returns>The stored value.</returns>
    private static object EncodeText(object value, bool utf16, bool list)
    {
        var text = list ? string.Join(';', ToList(value)) : ToText(value);
        return utf16 ? Encoding.Unicode.GetBytes($"{text}\0") : text;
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

    /// <summary>Converts a policy value to a star rating.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The rating from zero to five.</returns>
    private static int ToRating(object value) =>
        value is ushort rating ? Math.Min((int)rating, MaxRating) : throw new ArgumentException("The policy requires a ushort value.");

    /// <summary>Converts a file time to the text of its local date and time.</summary>
    /// <param name="value">A <see cref="FILETIME"/>.</param>
    /// <param name="format">The date format.</param>
    /// <returns>The formatted local time.</returns>
    private static string ToDate(object value, string format)
    {
        if (value is not FILETIME time)
        {
            throw new ArgumentException("The policy requires a FILETIME value.");
        }

        var ticks = ((long)time.dwHighDateTime << (sizeof(int) * BitsPerByte)) + (uint)time.dwLowDateTime;
        return DateTime.FromFileTime(ticks).ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>Determines whether text can be stored in a Latin-1 PNG chunk.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether every character is Latin-1 and not NUL.</returns>
    private static bool IsLatin(string text)
    {
        foreach (var character in text)
        {
            if (character is > 'ÿ' or '\0')
            {
                return false;
            }
        }

        return text.Length > 0;
    }
}
