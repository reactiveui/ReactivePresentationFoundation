// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Builds typed metadata values from text and encodes frames, so metadata tests contain no numeric literals.</summary>
internal static class BitmapMetadataTestValues
{
    /// <summary>The separator between the query and the value description of an assignment row.</summary>
    private const string AssignmentSeparator = " <= ";

    /// <summary>The suffix of an array type name.</summary>
    private const string ArraySuffix = "[]";

    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int PixelStride = 4;

    /// <summary>The width and height of the test pixel block.</summary>
    private const int Side = 2;

    /// <summary>The test image resolution.</summary>
    private const int Dpi = 96;

    /// <summary>Applies assignment rows of the form <c>query &lt;= type:value</c> with <see cref="BitmapMetadata.SetQuery"/>.</summary>
    /// <param name="metadata">The metadata to fill.</param>
    /// <param name="rows">The assignments.</param>
    internal static void Fill(BitmapMetadata metadata, params string[] rows)
    {
        foreach (var row in rows)
        {
            var split = row.IndexOf(AssignmentSeparator, StringComparison.Ordinal);
            metadata.SetQuery(row[..split], Parse(row[(split + AssignmentSeparator.Length)..]));
        }
    }

    /// <summary>Converts a <c>type:value</c> description, as <c>Describe</c> formats it, to a value.</summary>
    /// <param name="description">The description, for example <c>uint16:6</c> or <c>uint16[]:1,2</c>.</param>
    /// <returns>The value.</returns>
    internal static object Parse(string description)
    {
        var colon = description.IndexOf(':');
        var type = description[..colon];
        var text = description[(colon + 1)..];
        return type.EndsWith(ArraySuffix, StringComparison.Ordinal) ? ParseArray(type[..^ArraySuffix.Length], text) : ParseScalar(type, text);
    }

    /// <summary>Encodes one frame with the given metadata.</summary>
    /// <param name="encoder">The encoder.</param>
    /// <param name="metadata">The frame metadata, or null.</param>
    /// <returns>The encoded file.</returns>
    internal static byte[] Encode(BitmapEncoder encoder, BitmapMetadata? metadata)
    {
        encoder.Frames.Add(BitmapFrame.Create(CreatePixels(), null, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Creates a small opaque bitmap.</summary>
    /// <returns>The bitmap.</returns>
    internal static BitmapSource CreatePixels()
    {
        var result = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Side * Side * PixelStride], Side * PixelStride);
        result.Freeze();
        return result;
    }

    /// <summary>Parses a scalar of a named type.</summary>
    /// <param name="type">The type name.</param>
    /// <param name="text">The value text.</param>
    /// <returns>The value.</returns>
    private static object ParseScalar(string type, string text)
    {
        var invariant = CultureInfo.InvariantCulture;
        return type switch
        {
            "string" => text,
            "byte" => byte.Parse(text, invariant),
            "sbyte" => sbyte.Parse(text, invariant),
            "uint16" => ushort.Parse(text, invariant),
            "int16" => short.Parse(text, invariant),
            "uint32" => uint.Parse(text, invariant),
            "int32" => int.Parse(text, invariant),
            "uint64" => ulong.Parse(text, invariant),
            "int64" => long.Parse(text, invariant),
            "single" => float.Parse(text, invariant),
            "double" => double.Parse(text, invariant),
            "boolean" => bool.Parse(text),
            "blob" => new BitmapMetadataBlob(Convert.FromHexString(text)),
            _ => throw new ArgumentException($"Unknown value type {type}."),
        };
    }

    /// <summary>Parses an array of a named element type.</summary>
    /// <param name="type">The element type name.</param>
    /// <param name="text">The comma-separated elements.</param>
    /// <returns>The array.</returns>
    private static object ParseArray(string type, string text)
    {
        if (type == "string")
        {
            return text.Split(',');
        }

        var items = text.Split(',');
        var array = Array.CreateInstance(ScalarType(type), items.Length);
        for (var i = 0; i < items.Length; i++)
        {
            array.SetValue(ParseScalar(type, items[i]), i);
        }

        return array;
    }

    /// <summary>Gets the runtime type of a scalar type name.</summary>
    /// <param name="type">The type name.</param>
    /// <returns>The type.</returns>
    private static Type ScalarType(string type) => ParseScalar(type, type is "boolean" ? "true" : "0").GetType();
}
