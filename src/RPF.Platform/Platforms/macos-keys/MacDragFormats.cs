// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Maps the pasteboard types of a drag on macOS to the names of the data formats of the host and back. It uses no AppKit type, so it is tested on every platform.</summary>
internal static class MacDragFormats
{
    /// <summary>The pasteboard type of a file URL.</summary>
    internal const string FileUrlType = "public.file-url";

    /// <summary>The pasteboard type of plain text in UTF-8.</summary>
    internal const string TextType = "public.utf8-plain-text";

    /// <summary>The pasteboard type of HTML.</summary>
    internal const string HtmlType = "public.html";

    /// <summary>The pasteboard type of rich text.</summary>
    internal const string RtfType = "public.rtf";

    /// <summary>The pasteboard type of a TIFF image.</summary>
    internal const string TiffType = "public.tiff";

    /// <summary>The pasteboard type of a PNG image.</summary>
    internal const string PngType = "public.png";

    /// <summary>The pasteboard type that carries the complete host data object, so a drag between host windows loses nothing.</summary>
    internal const string PacketType = "application/x-rpf-data-object;version=1";

    /// <summary>The host format name of a list of files.</summary>
    internal const string FileDropFormat = "FileDrop";

    /// <summary>The host format name of Unicode text.</summary>
    internal const string UnicodeTextFormat = "UnicodeText";

    /// <summary>The host format name of plain text.</summary>
    internal const string TextFormat = "Text";

    /// <summary>The host format name of HTML.</summary>
    internal const string HtmlFormat = "HTML Format";

    /// <summary>The host format name of rich text.</summary>
    internal const string RtfFormat = "Rich Text Format";

    /// <summary>The host format name of a bitmap.</summary>
    internal const string BitmapFormat = "Bitmap";

    /// <summary>Gets the pasteboard types a window registers to receive drags.</summary>
    internal static IReadOnlyList<string> RegisteredTypes { get; } = [FileUrlType, TextType, HtmlType, RtfType, TiffType, PngType, PacketType];

    /// <summary>Lists the host formats that the types of a pasteboard stand for.</summary>
    /// <param name="types">The pasteboard types of the drag.</param>
    /// <returns>The format names, files first and text before images, each once.</returns>
    internal static List<string> FormatsOf(IReadOnlyList<string> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        List<string> formats = [];
        AddIf(formats, types, FileUrlType, FileDropFormat);
        AddIf(formats, types, TextType, UnicodeTextFormat);
        AddIf(formats, types, HtmlType, HtmlFormat);
        AddIf(formats, types, RtfType, RtfFormat);
        AddIf(formats, types, PngType, BitmapFormat);
        AddIf(formats, types, TiffType, BitmapFormat);
        return formats;
    }

    /// <summary>Gets the pasteboard type that carries a host format.</summary>
    /// <param name="format">The host format name.</param>
    /// <returns>The standard type of the format, or the name itself for a format that has none, which the host publishes under its own name.</returns>
    internal static string TypeOf(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return format switch
        {
            FileDropFormat => FileUrlType,
            UnicodeTextFormat or TextFormat => TextType,
            HtmlFormat => HtmlType,
            RtfFormat => RtfType,
            BitmapFormat => PngType,
            _ => format,
        };
    }

    /// <summary>Adds a format when its type is on the pasteboard and the format is not listed yet.</summary>
    /// <param name="formats">The formats found so far.</param>
    /// <param name="types">The pasteboard types.</param>
    /// <param name="type">The pasteboard type to look for.</param>
    /// <param name="format">The host format the type stands for.</param>
    private static void AddIf(List<string> formats, IReadOnlyList<string> types, string type, string format)
    {
        foreach (var present in types)
        {
            if (present == type && !formats.Contains(format))
            {
                formats.Add(format);
                return;
            }
        }
    }
}
