// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Platform.Input;

/// <summary>Writes and reads the clipboard HTML format, an HTML document behind a header of byte offsets (Windows <c>HTML Format</c>).</summary>
internal static class ClipboardHtml
{
    /// <summary>The header field that holds the byte offset of the fragment start.</summary>
    private const string StartFragmentField = "StartFragment:";

    /// <summary>The header field that holds the byte offset of the fragment end.</summary>
    private const string EndFragmentField = "EndFragment:";

    /// <summary>The marker that starts the HTML fragment.</summary>
    private const string StartMarker = "<!--StartFragment-->";

    /// <summary>The marker that ends the HTML fragment.</summary>
    private const string EndMarker = "<!--EndFragment-->";

    /// <summary>The markup written before an HTML fragment.</summary>
    private const string FragmentPrefix = $"<html><body>{StartMarker}";

    /// <summary>The markup written after an HTML fragment.</summary>
    private const string FragmentSuffix = $"{EndMarker}</body></html>";

    /// <summary>The longest header searched for offsets.</summary>
    private const int MaximumHeaderLength = 1024;

    /// <summary>The header with fixed width offsets, so that its length does not depend on them.</summary>
    private static readonly CompositeFormat Header = CompositeFormat.Parse(
        "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n");

    /// <summary>Wraps an HTML fragment in a document and the header with byte offsets.</summary>
    /// <param name="fragment">The HTML fragment.</param>
    /// <returns>The UTF-8 bytes.</returns>
    internal static byte[] Envelope(string fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);
        var body = FragmentPrefix + fragment + FragmentSuffix;
        var headerLength = string.Format(CultureInfo.InvariantCulture, Header, 0, 0, 0, 0).Length;
        var bodyLength = Encoding.UTF8.GetByteCount(body);
        var startFragment = headerLength + Encoding.UTF8.GetByteCount(FragmentPrefix);
        var endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
        var header = string.Format(CultureInfo.InvariantCulture, Header, headerLength, headerLength + bodyLength, startFragment, endFragment);
        return Encoding.UTF8.GetBytes(header + body);
    }

    /// <summary>Tests whether data starts with the clipboard HTML header.</summary>
    /// <param name="data">The data.</param>
    /// <returns>Whether the header is present.</returns>
    internal static bool HasHeader(ReadOnlySpan<byte> data) => data.StartsWith("Version:"u8);

    /// <summary>Extracts the fragment: by the header offsets when they are consistent, else by the fragment comments, else the markup after the header.</summary>
    /// <param name="data">The clipboard HTML bytes, with or without the header.</param>
    /// <returns>The fragment text.</returns>
    internal static string Fragment(ReadOnlySpan<byte> data)
    {
        var hasHeader = HasHeader(data);
        if (hasHeader && TryOffsets(data, out var start, out var end))
        {
            return Encoding.UTF8.GetString(data[start..end]);
        }

        var text = Encoding.UTF8.GetString(data);
        var open = text.IndexOf(StartMarker, StringComparison.OrdinalIgnoreCase);
        if (open >= 0)
        {
            open += StartMarker.Length;
            var close = text.IndexOf(EndMarker, open, StringComparison.OrdinalIgnoreCase);
            return close >= 0 ? text[open..close] : text[open..];
        }

        if (!hasHeader)
        {
            return text;
        }

        var markup = text.IndexOf('<');
        return markup < 0 ? string.Empty : text[markup..];
    }

    /// <summary>Reads the fragment byte range of the header.</summary>
    /// <param name="data">The data.</param>
    /// <param name="start">The first byte of the fragment.</param>
    /// <param name="end">The byte after the fragment.</param>
    /// <returns>Whether both offsets exist and select a range inside the data.</returns>
    private static bool TryOffsets(ReadOnlySpan<byte> data, out int start, out int end)
    {
        end = 0;
        var header = Encoding.ASCII.GetString(data[..Math.Min(data.Length, MaximumHeaderLength)]);
        return TryField(header, StartFragmentField, out start) && TryField(header, EndFragmentField, out end) && start <= end && end <= data.Length;
    }

    /// <summary>Reads one numeric header field.</summary>
    /// <param name="header">The header text.</param>
    /// <param name="field">The field name with its colon.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the field exists and holds a number.</returns>
    private static bool TryField(string header, string field, out int value)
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
}
