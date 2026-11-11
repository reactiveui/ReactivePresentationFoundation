// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Maps built-in containers to signatures, container GUIDs and metadata names.</summary>
internal static class BitmapContainers
{
    /// <summary>The minimum byte count that identifies every signature.</summary>
    private const int SignatureLength = 4;

    /// <summary>The formats that have a container GUID.</summary>
    private static readonly BitmapContainerFormat[] KnownFormats =
    [
        BitmapContainerFormat.Bmp,
        BitmapContainerFormat.Gif,
        BitmapContainerFormat.Jpeg,
        BitmapContainerFormat.Png,
        BitmapContainerFormat.Tiff,
        BitmapContainerFormat.Icon,
        BitmapContainerFormat.Wmp,
    ];

    /// <summary>The leading PNG signature bytes.</summary>
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>The leading icon signature bytes.</summary>
    private static readonly byte[] IconSignature = [0, 0, 1, 0];

    /// <summary>The little-endian TIFF signature bytes.</summary>
    private static readonly byte[] TiffLittle = [0x49, 0x49, 0x2A, 0];

    /// <summary>The big-endian TIFF signature bytes.</summary>
    private static readonly byte[] TiffBig = [0x4D, 0x4D, 0, 0x2A];

    /// <summary>The leading JPEG XR signature bytes.</summary>
    private static readonly byte[] WmpSignature = [0x49, 0x49, 0xBC];

    /// <summary>Identifies a container from its leading bytes.</summary>
    /// <param name="bytes">The encoded data.</param>
    /// <returns>The detected format, or <see cref="BitmapContainerFormat.Unknown"/>.</returns>
    internal static BitmapContainerFormat Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < SignatureLength)
        {
            return BitmapContainerFormat.Unknown;
        }

        if (bytes.StartsWith(PngSignature))
        {
            return BitmapContainerFormat.Png;
        }

        if (bytes.StartsWith("BM"u8))
        {
            return BitmapContainerFormat.Bmp;
        }

        return bytes.StartsWith("GIF8"u8) ? BitmapContainerFormat.Gif : DetectOther(bytes);
    }

    /// <summary>Gets the container GUID of a format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The WIC container format GUID, or empty for unknown formats.</returns>
    internal static Guid GetGuid(BitmapContainerFormat format) => format switch
    {
        BitmapContainerFormat.Bmp => new Guid("0af1d87e-fcfe-4188-bdeb-a7906471cbe3"),
        BitmapContainerFormat.Gif => new Guid("1f8a5601-7d4d-4cbd-9c82-1bc8d4eeb9a5"),
        BitmapContainerFormat.Jpeg => new Guid("19e4a5aa-5662-4fc5-a0c0-1758028e1057"),
        BitmapContainerFormat.Png => new Guid("1b7cfaf4-713f-473c-bbcd-6137425faeaf"),
        BitmapContainerFormat.Tiff => new Guid("163bcc30-e2e9-4f0b-961d-a3e9fdb788a3"),
        BitmapContainerFormat.Wmp => new Guid("57a37caa-367a-4540-916b-f183c5093a4b"),
        BitmapContainerFormat.Icon => new Guid("a3a860c4-338f-4c17-919a-fba4b5628f21"),
        _ => Guid.Empty,
    };

    /// <summary>Gets the built-in format of a container GUID.</summary>
    /// <param name="guid">The WIC container format GUID.</param>
    /// <returns>The matching format, or unknown.</returns>
    internal static BitmapContainerFormat FromGuid(Guid guid)
    {
        foreach (var format in KnownFormats)
        {
            if (GetGuid(format) == guid)
            {
                return format;
            }
        }

        return BitmapContainerFormat.Unknown;
    }

    /// <summary>Gets the WIC metadata short name that applies to a container.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The short name, or null when the container has no metadata handler.</returns>
    internal static string? GetMetadataName(BitmapContainerFormat format) => format switch
    {
        BitmapContainerFormat.Gif => "gif",
        BitmapContainerFormat.Jpeg => "jpg",
        BitmapContainerFormat.Png => "png",
        BitmapContainerFormat.Tiff => "tiff",
        _ => null,
    };

    /// <summary>Identifies the formats whose signatures need more than a prefix comparison.</summary>
    /// <param name="bytes">The encoded data.</param>
    /// <returns>The detected format.</returns>
    private static BitmapContainerFormat DetectOther(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(IconSignature))
        {
            return BitmapContainerFormat.Icon;
        }

        if (bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            return BitmapContainerFormat.Jpeg;
        }

        if (bytes.StartsWith(TiffLittle) || bytes.StartsWith(TiffBig))
        {
            return BitmapContainerFormat.Tiff;
        }

        return bytes.StartsWith(WmpSignature) ? BitmapContainerFormat.Wmp : BitmapContainerFormat.Unknown;
    }
}
