// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Maps the names of the framework's data formats to the clipboard formats of Windows and back.</summary>
internal static class OleFormatMap
{
    /// <summary>The framework name of Unicode text, <c>DataFormats.UnicodeText</c>.</summary>
    internal const string UnicodeText = "UnicodeText";

    /// <summary>The framework name of ANSI text, <c>DataFormats.Text</c>.</summary>
    internal const string Text = "Text";

    /// <summary>The framework name of OEM text, <c>DataFormats.OemText</c>.</summary>
    internal const string OemText = "OEMText";

    /// <summary>The framework name of a file drop list, <c>DataFormats.FileDrop</c>.</summary>
    internal const string FileDrop = "FileDrop";

    /// <summary>The framework name of a bitmap, <c>DataFormats.Bitmap</c>.</summary>
    internal const string Bitmap = "Bitmap";

    /// <summary>The framework and registered name of HTML, <c>DataFormats.Html</c>.</summary>
    internal const string Html = "HTML Format";

    /// <summary>The framework and registered name of rich text, <c>DataFormats.Rtf</c>.</summary>
    internal const string Rtf = "Rich Text Format";

    /// <summary>The framework and registered name of XAML, <c>DataFormats.Xaml</c>.</summary>
    internal const string Xaml = "Xaml";

    /// <summary>Gets the clipboard format that carries a framework format.</summary>
    /// <param name="name">The framework format name.</param>
    /// <param name="services">The operating system services, which register formats that have no standard id.</param>
    /// <returns>The format id, or zero when it cannot be registered.</returns>
    internal static ushort IdOf(string name, IOleServices services) => name switch
    {
        UnicodeText => OleConstants.FormatUnicodeText,
        Text => OleConstants.FormatText,
        OemText => OleConstants.FormatOemText,
        FileDrop => OleConstants.FormatDrop,
        Bitmap => OleConstants.FormatDib,
        _ => services.RegisterFormat(name),
    };

    /// <summary>Gets the framework format that a clipboard format carries.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="services">The operating system services, which name registered formats.</param>
    /// <returns>The framework format name, or null for a format that has none.</returns>
    internal static string? NameOf(ushort format, IOleServices services) => format switch
    {
        OleConstants.FormatUnicodeText => UnicodeText,
        OleConstants.FormatText => Text,
        OleConstants.FormatOemText => OemText,
        OleConstants.FormatDrop => FileDrop,
        OleConstants.FormatDib or OleConstants.FormatDibV5 or OleConstants.FormatBitmap => Bitmap,
        _ => services.FormatName(format),
    };

    /// <summary>Gets whether a framework format is one of the three text formats.</summary>
    /// <param name="name">The framework format name.</param>
    /// <returns><see langword="true"/> for text, ANSI text and OEM text.</returns>
    internal static bool IsText(string name) => name is UnicodeText or Text or OemText;

    /// <summary>Lists the clipboard formats that the dragged data is offered in. Text is offered in all three text formats, rendered from the best text record.</summary>
    /// <param name="records">The dragged data, as framework format names and bytes.</param>
    /// <param name="services">The operating system services.</param>
    /// <returns>The offered formats, in the order of the records.</returns>
    internal static List<OfferedFormat> Offer(List<(string Name, byte[] Data)> records, IOleServices services)
    {
        List<OfferedFormat> offered = [];
        var textRecord = BestText(records);
        foreach (var (name, _) in records)
        {
            if (IsText(name))
            {
                AddText(offered, textRecord);
                continue;
            }

            var format = IdOf(name, services);
            if (format != 0 && !Contains(offered, format))
            {
                offered.Add(new(format, name));
            }
        }

        return offered;
    }

    /// <summary>Gets the text record that renders the text formats: Unicode text, then ANSI text, then OEM text.</summary>
    /// <param name="records">The dragged data.</param>
    /// <returns>The record name, or null when there is no text.</returns>
    private static string? BestText(List<(string Name, byte[] Data)> records)
    {
        string? best = null;
        foreach (var (name, _) in records)
        {
            if (name == UnicodeText)
            {
                return name;
            }

            if (IsText(name) && (best is null || name == Text))
            {
                best = name;
            }
        }

        return best;
    }

    /// <summary>Adds the three text formats once.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="textRecord">The record that renders them.</param>
    private static void AddText(List<OfferedFormat> offered, string? textRecord)
    {
        if (textRecord is null || Contains(offered, OleConstants.FormatUnicodeText))
        {
            return;
        }

        offered.Add(new(OleConstants.FormatUnicodeText, textRecord));
        offered.Add(new(OleConstants.FormatText, textRecord));
        offered.Add(new(OleConstants.FormatOemText, textRecord));
    }

    /// <summary>Gets whether a format is already offered.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="format">The clipboard format id.</param>
    /// <returns><see langword="true"/> when it is offered.</returns>
    private static bool Contains(List<OfferedFormat> offered, ushort format)
    {
        foreach (var item in offered)
        {
            if (item.Format == format)
            {
                return true;
            }
        }

        return false;
    }
}
