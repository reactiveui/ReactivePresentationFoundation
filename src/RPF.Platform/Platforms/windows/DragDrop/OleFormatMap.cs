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

    /// <summary>The registered name of the string format that WPF writes next to the text formats, <c>DataFormats.StringFormat</c>.</summary>
    internal const string StringFormat = "System.String";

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

    /// <summary>The framework name of an enhanced metafile, <c>DataFormats.EnhancedMetafile</c>, carried by <c>CF_ENHMETAFILE</c>.</summary>
    internal const string EnhancedMetafile = "EnhancedMetafile";

    /// <summary>The framework name of a metafile picture, <c>DataFormats.MetafilePicture</c>, carried by <c>CF_METAFILEPICT</c>.</summary>
    internal const string MetafilePicture = "MetaFilePict";

    /// <summary>The registered name of the descriptor of virtual files, <c>CFSTR_FILEDESCRIPTORW</c>.</summary>
    internal const string FileGroupDescriptor = "FileGroupDescriptorW";

    /// <summary>The registered name of the contents of virtual files, <c>CFSTR_FILECONTENTS</c>; the record of the first file has this name.</summary>
    internal const string FileContents = "FileContents";

    /// <summary>The registered name of the item id lists of shell items, <c>CFSTR_SHELLIDLIST</c>.</summary>
    internal const string ShellIdListArray = "Shell IDList Array";

    /// <summary>The registered name of PNG images.</summary>
    internal const string Png = "PNG";

    /// <summary>The registered name that carries the original encoded bytes of a bitmap.</summary>
    internal const string EncodedBitmap = "application/x-rpf-bitmap-encoded";

    /// <summary>The prefix of the record names of the contents of the second and later files, followed by the index.</summary>
    internal const string FileContentsPrefix = "FileContents#";

    /// <summary>The rank of the original encoded bytes of a bitmap.</summary>
    private const int RankEncoded = 0;

    /// <summary>The rank of PNG.</summary>
    private const int RankPng = 1;

    /// <summary>The rank of a device-independent bitmap with alpha.</summary>
    private const int RankDibV5 = 2;

    /// <summary>The rank of a device-independent bitmap.</summary>
    private const int RankDib = 3;

    /// <summary>The rank of a GDI bitmap.</summary>
    private const int RankBitmap = 4;

    /// <summary>Gets the name of the record that holds the contents of a file.</summary>
    /// <param name="index">The index of the file in the descriptor.</param>
    /// <returns><see cref="FileContents"/> for the first file, otherwise the prefix and the index.</returns>
    internal static string FileContentsRecord(int index) => index == 0 ? FileContents : string.Concat(FileContentsPrefix, index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Gets the index of the file that a record holds the contents of.</summary>
    /// <param name="record">The record name.</param>
    /// <returns>The index, or minus one when the record does not hold the contents of a file.</returns>
    internal static int FileContentsIndex(string record)
    {
        if (record == FileContents)
        {
            return 0;
        }

        if (!record.StartsWith(FileContentsPrefix, StringComparison.Ordinal))
        {
            return -1;
        }

        var digits = record.AsSpan(FileContentsPrefix.Length);
        return int.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var index) ? index : -1;
    }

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
        EnhancedMetafile => OleConstants.FormatEnhancedMetafile,
        MetafilePicture => OleConstants.FormatMetafilePicture,
        _ => services.RegisterFormat(FileContentsIndex(name) >= 0 ? FileContents : name),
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
        OleConstants.FormatEnhancedMetafile => EnhancedMetafile,
        OleConstants.FormatMetafilePicture => MetafilePicture,
        _ => RegisteredName(services.FormatName(format)),
    };

    /// <summary>Gets whether a framework format is one of the three text formats.</summary>
    /// <param name="name">The framework format name.</param>
    /// <returns><see langword="true"/> for text, ANSI text and OEM text.</returns>
    internal static bool IsText(string name) => name is UnicodeText or Text or OemText;

    /// <summary>Gets how much a clipboard format of a bitmap is preferred when it is read: the original bytes, PNG, then the device-independent bitmaps with alpha first.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="services">The operating system services, which name registered formats.</param>
    /// <returns>A rank; the lowest is read first.</returns>
    internal static int BitmapRank(ushort format, IOleServices services) => format switch
    {
        OleConstants.FormatDibV5 => RankDibV5,
        OleConstants.FormatDib => RankDib,
        OleConstants.FormatBitmap => RankBitmap,
        _ => services.FormatName(format) == EncodedBitmap ? RankEncoded : RankPng,
    };

    /// <summary>Lists the clipboard formats that the dragged data is offered in. Text is offered in all three text formats, rendered from the best text record.</summary>
    /// <param name="records">The dragged data, as framework format names and bytes.</param>
    /// <param name="services">The operating system services.</param>
    /// <param name="clipboard">Whether the formats go to the clipboard, which lists the text as WPF does: ANSI text, the string format and Unicode text, and leaves OEM text to Windows.</param>
    /// <returns>The offered formats, in the order of the records.</returns>
    internal static List<OfferedFormat> Offer(List<(string Name, byte[] Data)> records, IOleServices services, bool clipboard = false)
    {
        List<OfferedFormat> offered = [];
        var textRecord = BestText(records);
        foreach (var (name, _) in records)
        {
            if (IsText(name))
            {
                AddText(offered, textRecord, services, clipboard);
            }
            else if (name == Bitmap)
            {
                AddBitmap(offered, services);
            }
            else
            {
                AddOne(offered, name, services);
            }
        }

        return offered;
    }

    /// <summary>Gets the registered name that a framework format has.</summary>
    /// <param name="registered">The registered name, or null for a standard or unknown format.</param>
    /// <returns>The framework name; the registered names of PNG and of the original bitmap bytes carry the bitmap.</returns>
    private static string? RegisteredName(string? registered) => registered is Png or EncodedBitmap ? Bitmap : registered;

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
    /// <param name="services">The operating system services.</param>
    /// <param name="clipboard">Whether the formats go to the clipboard.</param>
    private static void AddText(List<OfferedFormat> offered, string? textRecord, IOleServices services, bool clipboard)
    {
        if (textRecord is null || Contains(offered, OleConstants.FormatUnicodeText, -1))
        {
            return;
        }

        if (clipboard)
        {
            offered.Add(new(OleConstants.FormatText, textRecord));
            AddRegistered(offered, StringFormat, textRecord, services);
            offered.Add(new(OleConstants.FormatUnicodeText, textRecord));
            return;
        }

        offered.Add(new(OleConstants.FormatUnicodeText, textRecord));
        offered.Add(new(OleConstants.FormatText, textRecord));
        offered.Add(new(OleConstants.FormatOemText, textRecord));
    }

    /// <summary>Adds the formats of a bitmap: the original bytes, PNG, and the device-independent bitmaps with and without alpha.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="services">The operating system services.</param>
    private static void AddBitmap(List<OfferedFormat> offered, IOleServices services)
    {
        if (Contains(offered, OleConstants.FormatDib, -1))
        {
            return;
        }

        offered.Add(new(OleConstants.FormatDib, Bitmap));
        offered.Add(new(OleConstants.FormatDibV5, Bitmap));
        AddRegistered(offered, Png, Bitmap, services);
        AddRegistered(offered, EncodedBitmap, Bitmap, services);
    }

    /// <summary>Adds a registered format that a record renders.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="registered">The registered name.</param>
    /// <param name="record">The record that renders it.</param>
    /// <param name="services">The operating system services.</param>
    private static void AddRegistered(List<OfferedFormat> offered, string registered, string record, IOleServices services)
    {
        var format = services.RegisterFormat(registered);
        if (format != 0 && !Contains(offered, format, -1))
        {
            offered.Add(new(format, record));
        }
    }

    /// <summary>Adds the format of a record that is not text or a bitmap.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="name">The record name.</param>
    /// <param name="services">The operating system services.</param>
    private static void AddOne(List<OfferedFormat> offered, string name, IOleServices services)
    {
        var format = IdOf(name, services);
        var file = FileContentsIndex(name);
        if (format != 0 && !Contains(offered, format, file))
        {
            offered.Add(new(format, name, file, MediaOf(format, file)));
        }
    }

    /// <summary>Gets the storage kinds that a format is rendered in.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="fileIndex">The index of the file for the contents of a file, otherwise minus one.</param>
    /// <returns>Streams and global memory for the contents of a file, a handle for metafiles, otherwise global memory.</returns>
    private static uint MediaOf(ushort format, int fileIndex) => (format, fileIndex) switch
    {
        (OleConstants.FormatEnhancedMetafile, _) => OleConstants.MediumEnhancedMetafile,
        (OleConstants.FormatMetafilePicture, _) => OleConstants.MediumMetafilePicture,
        (_, >= 0) => OleConstants.MediumStream | OleConstants.MediumGlobal,
        _ => OleConstants.MediumGlobal,
    };

    /// <summary>Gets whether a format is already offered.</summary>
    /// <param name="offered">The offered formats.</param>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="index">The part of the aspect.</param>
    /// <returns><see langword="true"/> when it is offered.</returns>
    private static bool Contains(List<OfferedFormat> offered, ushort format, int index)
    {
        foreach (var item in offered)
        {
            if (item.Format == format && item.Index == index)
            {
                return true;
            }
        }

        return false;
    }
}
