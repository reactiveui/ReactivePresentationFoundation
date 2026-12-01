// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <summary>Reads HTML that other applications put on the clipboard, which is arbitrary markup rather than the fragments RPF writes.</summary>
internal static partial class RichHtmlCodec
{
    /// <summary>The header field that holds the byte offset of the fragment start.</summary>
    private const string StartFragmentField = "StartFragment:";

    /// <summary>The header field that holds the byte offset of the fragment end.</summary>
    private const string EndFragmentField = "EndFragment:";

    /// <summary>The comment that marks the fragment start.</summary>
    private const string StartFragmentMarker = "<!--StartFragment-->";

    /// <summary>The comment that marks the fragment end.</summary>
    private const string EndFragmentMarker = "<!--EndFragment-->";

    /// <summary>The longest header that is searched for fragment offsets.</summary>
    private const int MaximumHeaderBytes = 4_096;

    /// <summary>Reads clipboard HTML without rejecting content it cannot represent: unknown elements and attributes are transparent or ignored.</summary>
    /// <param name="bytes">The clipboard payload, with or without the clipboard HTML header.</param>
    /// <returns>The flow document.</returns>
    /// <exception cref="FormatException">The payload exceeds the size limit.</exception>
    internal static FlowDocument ReadTolerant(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The HTML fragment exceeds the size limit.");
        }

        var document = RichHtmlImporter.Import(ExtractFragment(bytes));
        if (string.IsNullOrWhiteSpace(document.PlainText))
        {
            throw new FormatException("The HTML fragment holds no content.");
        }

        MaterializeHtmlFormatting(document, null, null);
        return document;
    }

    /// <summary>Decodes one embedded image without reading remote or local files.</summary>
    /// <param name="source">The image source.</param>
    /// <param name="bitmap">The decoded bitmap when available.</param>
    /// <returns>Whether the source is a PNG or JPEG data URI that decodes.</returns>
    internal static bool TryReadEmbeddedImage(string source, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Media.Imaging.BitmapSource? bitmap)
    {
        try
        {
            bitmap = ReadImage(source.Trim());
            return bitmap.PixelWidth > 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or FormatException or ArgumentException or InvalidOperationException or IOException or OverflowException)
        {
            bitmap = null;
            return false;
        }
    }

    /// <summary>Decodes the payload and cuts out the fragment that the clipboard HTML header or the fragment comments delimit.</summary>
    /// <param name="bytes">The clipboard payload.</param>
    /// <returns>The HTML text.</returns>
    internal static string ExtractFragment(ReadOnlySpan<byte> bytes)
    {
        var hasHeader = bytes.StartsWith("Version:"u8);
        if (hasHeader && TryHeaderFragment(bytes, out var fragment))
        {
            return Encoding.UTF8.GetString(fragment);
        }

        var text = Encoding.UTF8.GetString(bytes);
        var start = text.IndexOf(StartFragmentMarker, StringComparison.OrdinalIgnoreCase);
        if (start >= 0)
        {
            start += StartFragmentMarker.Length;
            var end = text.IndexOf(EndFragmentMarker, start, StringComparison.OrdinalIgnoreCase);
            return end >= 0 ? text[start..end] : text[start..];
        }

        return hasHeader ? SkipHeader(text) : text;
    }

    /// <summary>Reads the fragment offsets of the clipboard HTML header.</summary>
    /// <param name="bytes">The clipboard payload.</param>
    /// <param name="fragment">The fragment bytes.</param>
    /// <returns>Whether the header holds a consistent byte range inside the payload.</returns>
    private static bool TryHeaderFragment(ReadOnlySpan<byte> bytes, out ReadOnlySpan<byte> fragment)
    {
        fragment = default;
        var header = Encoding.ASCII.GetString(bytes[..Math.Min(bytes.Length, MaximumHeaderBytes)]);
        if (!TryHeaderValue(header, StartFragmentField, out var start) || !TryHeaderValue(header, EndFragmentField, out var end) || end < start || end > bytes.Length)
        {
            return false;
        }

        fragment = bytes[start..end];
        return true;
    }

    /// <summary>Reads one numeric field of the clipboard HTML header.</summary>
    /// <param name="header">The header text.</param>
    /// <param name="field">The field name with its colon.</param>
    /// <param name="value">The field value.</param>
    /// <returns>Whether the field exists and is a number.</returns>
    private static bool TryHeaderValue(string header, string field, out int value)
    {
        value = 0;
        var index = header.IndexOf(field, StringComparison.Ordinal);
        if (index < 0)
        {
            return false;
        }

        index += field.Length;
        var end = index;
        while (end < header.Length && char.IsAsciiDigit(header[end]))
        {
            end++;
        }

        return int.TryParse(header.AsSpan(index, end - index), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Removes a clipboard HTML header whose offsets cannot be used.</summary>
    /// <param name="text">The payload text.</param>
    /// <returns>The text from the first markup character on.</returns>
    private static string SkipHeader(string text)
    {
        var markup = text.IndexOf('<');
        return markup < 0 ? string.Empty : text[markup..];
    }
}
