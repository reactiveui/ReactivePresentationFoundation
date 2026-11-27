// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Maps the host's clipboard format names to Wayland MIME types and back.</summary>
internal static class ClipboardMimeMap
{
    /// <summary>The MIME type carrying the complete host data object, so copies between host windows lose nothing.</summary>
    internal const string PrivatePacketMime = "application/x-rpf-data-object;version=1";

    /// <summary>The MIME type of a list of file URIs.</summary>
    private const string UriListMime = "text/uri-list";

    /// <summary>The MIME type GNOME file managers use for copied files: an action line followed by the URIs.</summary>
    private const string GnomeFilesMime = "x-special/gnome-copied-files";

    /// <summary>The MIME type for an encoded bitmap the host wrote.</summary>
    private const string EncodedBitmapMime = "application/x-rpf-bitmap-encoded";

    /// <summary>The length of the RIFF header that precedes the WebP chunk type.</summary>
    private const int RiffHeaderLength = 12;

    /// <summary>The offset of the form type inside a RIFF header.</summary>
    private const int RiffFormOffset = 8;

    /// <summary>The length of a four-character code.</summary>
    private const int FourCcLength = 4;

    /// <summary>Gets the PNG file signature; it has bytes above 0x7F, so it is a byte list and not a UTF-8 literal.</summary>
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Gets the JPEG start-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    /// <summary>Lists the MIME types to advertise for a format.</summary>
    /// <param name="name">The host format name.</param>
    /// <param name="data">The format data, used to recognise image encodings.</param>
    /// <returns>The MIME types, or none when the format has no external form.</returns>
    internal static List<string> ExternalMimes(string name, ReadOnlySpan<byte> data) => name switch
    {
        "UnicodeText" => ["text/plain;charset=utf-8", "text/plain"],
        "Text" => ["text/plain"],
        "Rich Text Format" => ["text/rtf"],
        "HTML Format" => ["text/html"],
        "Csv" => ["text/csv"],
        "Xaml" => ["application/xaml+xml"],
        "XamlPackage" => ["application/vnd.ms-wpf.xaml.package"],
        "Bitmap" => BitmapMimes(data),
        "FileDrop" => [UriListMime, GnomeFilesMime],
        _ when name.Contains('/') && !name.Contains('\0') => [name],
        _ => [],
    };

    /// <summary>Gets the host format name for a MIME type.</summary>
    /// <param name="mime">The MIME type.</param>
    /// <returns>The host format name, or null for the private packet type.</returns>
    internal static string? CanonicalName(string mime)
    {
        if (mime == PrivatePacketMime)
        {
            return null;
        }

        var lower = mime.ToLowerInvariant();
        return lower switch
        {
            "text/plain;charset=utf-8" or "text/plain;charset=utf8" or "text/plain" or "utf8_string" or "string" => "UnicodeText",
            "text/rtf" or "application/rtf" => "Rich Text Format",
            "text/html" => "HTML Format",
            "text/csv" => "Csv",
            "application/xaml+xml" => "Xaml",
            "application/vnd.ms-wpf.xaml.package" => "XamlPackage",
            EncodedBitmapMime => "Bitmap",
            UriListMime or GnomeFilesMime => "FileDrop",
            _ when lower.StartsWith("image/", StringComparison.Ordinal) => "Bitmap",
            _ => mime,
        };
    }

    /// <summary>Gets the bytes to serve for a MIME type of a format: file lists are written as URI lists, everything else is served as it is.</summary>
    /// <param name="name">The host format name.</param>
    /// <param name="mime">The MIME type.</param>
    /// <param name="data">The host record data.</param>
    /// <returns>The bytes for the MIME type.</returns>
    internal static byte[] ExternalPayload(string name, string mime, byte[] data)
    {
        if (name != ClipboardFileList.RecordName)
        {
            return data;
        }

        var uris = ClipboardFileList.ToUriList(ClipboardFileList.DecodeRecord(data));
        if (mime != GnomeFilesMime)
        {
            return uris;
        }

        var lines = Encoding.UTF8.GetString(uris).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
        return Encoding.UTF8.GetBytes($"copy\n{lines}");
    }

    /// <summary>Gets the host record data for the bytes received for a MIME type: URI lists become file lists, everything else is kept.</summary>
    /// <param name="mime">The MIME type.</param>
    /// <param name="data">The received bytes.</param>
    /// <returns>The host record data.</returns>
    internal static byte[] InternalPayload(string mime, byte[] data)
    {
        var lower = mime.ToLowerInvariant();
        if (lower is not (UriListMime or GnomeFilesMime))
        {
            return data;
        }

        var paths = ClipboardFileList.FromUriList(lower == GnomeFilesMime ? SkipActionLine(data) : data);
        return ClipboardFileList.EncodeRecord(paths);
    }

    /// <summary>Orders offered MIME types so richer representations are read first.</summary>
    /// <param name="mimes">The offered MIME types.</param>
    /// <returns>The types in preference order.</returns>
    internal static List<string> Ordered(IReadOnlyList<string> mimes)
    {
        ArgumentNullException.ThrowIfNull(mimes);
        List<string> ordered = [with(mimes.Count)];
        List<MimeRank> ranks = [with(mimes.Count)];
        foreach (var mime in mimes)
        {
            var rank = Rank(mime);
            var position = ordered.Count;
            while (position > 0 && ranks[position - 1] > rank)
            {
                position--;
            }

            ordered.Insert(position, mime);
            ranks.Insert(position, rank);
        }

        return ordered;
    }

    /// <summary>Removes the leading action line of the GNOME copied files format.</summary>
    /// <param name="data">The received bytes.</param>
    /// <returns>The URIs.</returns>
    private static ReadOnlySpan<byte> SkipActionLine(ReadOnlySpan<byte> data)
    {
        var newline = data.IndexOf((byte)'\n');
        return newline < 0 ? data : data[(newline + 1)..];
    }

    /// <summary>Ranks a MIME type; lower ranks are read first.</summary>
    /// <param name="mime">The MIME type.</param>
    /// <returns>The rank.</returns>
    private static MimeRank Rank(string mime)
    {
        var lower = mime.ToLowerInvariant();
        return lower switch
        {
            EncodedBitmapMime => MimeRank.EncodedBitmap,
            UriListMime or GnomeFilesMime => MimeRank.FileList,
            "text/plain;charset=utf-8" or "text/plain;charset=utf8" => MimeRank.Utf8Text,
            "text/rtf" or "application/rtf" => MimeRank.RichText,
            "text/html" => MimeRank.Html,
            "text/csv" => MimeRank.Csv,
            "application/xaml+xml" => MimeRank.Xaml,
            "application/vnd.ms-wpf.xaml.package" => MimeRank.XamlPackage,
            _ when lower.StartsWith("image/", StringComparison.Ordinal) => MimeRank.Image,
            "text/plain" or "utf8_string" or "string" => MimeRank.LegacyText,
            _ => MimeRank.Other,
        };
    }

    /// <summary>Lists the MIME types for bitmap data: the private one and the standard one the bytes match.</summary>
    /// <param name="data">The encoded image.</param>
    /// <returns>The MIME types.</returns>
    private static List<string> BitmapMimes(ReadOnlySpan<byte> data)
    {
        List<string> mimes = [EncodedBitmapMime];
        var detected = ImageMime(data);
        if (detected is not null)
        {
            mimes.Add(detected);
        }

        return mimes;
    }

    /// <summary>Recognises an image encoding from its leading bytes.</summary>
    /// <param name="data">The encoded image.</param>
    /// <returns>The MIME type, or null when unrecognised.</returns>
    private static string? ImageMime(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith(PngSignature))
        {
            return "image/png";
        }

        if (data.StartsWith("BM"u8))
        {
            return "image/bmp";
        }

        if (data.StartsWith(JpegSignature))
        {
            return "image/jpeg";
        }

        if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8))
        {
            return "image/gif";
        }

        return IsWebp(data) ? "image/webp" : null;
    }

    /// <summary>Checks for a RIFF container holding WebP.</summary>
    /// <param name="data">The encoded image.</param>
    /// <returns>Whether the bytes are WebP.</returns>
    private static bool IsWebp(ReadOnlySpan<byte> data) =>
        data.Length >= RiffHeaderLength && data[..FourCcLength].SequenceEqual("RIFF"u8) && data.Slice(RiffFormOffset, FourCcLength).SequenceEqual("WEBP"u8);
}
