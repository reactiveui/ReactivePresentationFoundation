// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>Coordinates bounded flow-document stream and clipboard representations.</summary>
internal static class RichDocumentFormats
{
    /// <summary>The bounded stream transfer buffer length.</summary>
    private const int StreamBufferLength = 8_192;

    /// <summary>The formats paste tries, richest first; the HTML reader is an RPF addition between RTF and text.</summary>
    private static readonly string[] PasteFormats =
    [
        DataFormats.XamlPackage,
        DataFormats.Xaml,
        DataFormats.Rtf,
        DataFormats.Html,
        DataFormats.UnicodeText,
        DataFormats.Text,
    ];

    /// <summary>Creates independently owned clipboard representations of the selection.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "confirm">Asks whether a format may be added to the data object, as the SettingData event does; null adds every format.</param>
    /// <returns>The data object.</returns>
    internal static IDataObject CopySelection(TextRange range, Func<IDataObject, string, bool>? confirm = null)
    {
        var data = new DataObject();
        var offset = range.Start.Utf16Offset;
        var length = range.End.Utf16Offset - offset;
        var document = range.Start.Document;
        var cells = TextEditorTables.ExtractCells(range);
        var text = range.Text;

        // The order and the conditions follow TextEditorCopyPaste._CreateDataObject: the text formats only for a range with text,
        // the XAML package only for content with images, then RTF, the bitmap of a single image, and XAML. The HTML format is an RPF addition.
        AddTextFormats(data, text, confirm);
        var hasImage = cells is null && HasImage(document, offset, length);
        if (hasImage)
        {
            AddXamlPackage(data, GetRichSource(cells, document, offset, length), confirm);
        }

        if (Allowed(data, DataFormats.Rtf, confirm))
        {
            data.SetData(DataFormats.Rtf, Encoding.UTF8.GetString(RichRtfCodec.Write(GetRichSource(cells, document, offset, length))), false);
        }

        if (hasImage && length == 1)
        {
            AddBitmap(data, document, offset, confirm);
        }

        if (Allowed(data, DataFormats.Xaml, confirm))
        {
            data.SetData(DataFormats.Xaml, RichXamlCodec.Write(GetRichSource(cells, document, offset, length)), false);
        }

        if (Allowed(data, DataFormats.Html, confirm))
        {
            data.SetData(DataFormats.Html, WriteHtml(cells, document, offset, length), false);
        }

        return data;
    }

    /// <summary>Checks the supported stream format names.</summary>
    /// <param name = "format">The format name.</param>
    /// <returns>Whether a codec exists.</returns>
    internal static bool IsSupported(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return format == DataFormats.Text || format == DataFormats.UnicodeText || format == DataFormats.Rtf
            || format == DataFormats.Html || format == DataFormats.Xaml || format == DataFormats.XamlPackage;
    }

    /// <summary>Parses content before replacing the selection.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "stream">The readable source.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "tolerantHtml">Whether HTML is read leniently, as clipboard HTML from other applications needs.</param>
    internal static void Load(TextRange range, Stream stream, string format, bool tolerantHtml = false)
    {
        ArgumentNullException.ThrowIfNull(stream);
        EnsureSupported(format);
        var bytes = ReadBounded(stream);
        var plain = format == DataFormats.Text || format == DataFormats.UnicodeText;
        if (range.IsTableCellRange)
        {
            // WPF replaces the text of a table cell range with plain text, and leaves it alone for the formats with markup.
            if (plain)
            {
                range.Text = DecodeText(bytes);
            }
        }
        else if (plain)
        {
            range.ReplaceFragment(ReadPlainText(DecodeText(bytes)));
        }
        else
        {
            range.ReplaceFragment(Read(bytes, format, tolerantHtml));
        }
    }

    /// <summary>Reads a caller-owned stream under the document payload limit.</summary>
    /// <param name = "stream">The source stream.</param>
    /// <returns>The payload snapshot.</returns>
    internal static byte[] ReadBounded(Stream stream)
    {
        if (!stream.CanRead)
        {
            throw new ArgumentException("The source stream must be readable.", nameof(stream));
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[StreamBufferLength];
        int count;
        while ((count = stream.Read(chunk)) != 0)
        {
            if (buffer.Length + count > RichXamlCodec.MaximumBytes)
            {
                throw new FormatException("The document payload exceeds the size limit.");
            }

            buffer.Write(chunk, 0, count);
        }

        return buffer.ToArray();
    }

    /// <summary>Writes the selected fragment.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "stream">The writable destination.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "preserveTextElements">Whether custom text element types keep their own name in XAML output.</param>
    internal static void Save(TextRange range, Stream stream, string format, bool preserveTextElements = false)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanWrite)
        {
            throw new ArgumentException("The destination stream must be writable.", nameof(stream));
        }

        EnsureSupported(format);
        var fragment = ExtractFragment(range, format, preserveTextElements);
        var bytes = Write(fragment, format, range.Text, preserveTextElements);
        stream.Write(bytes);
    }

    /// <summary>Reads the most expressive clipboard representation that parses, starting at the format paste selected.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "data">The clipboard representations.</param>
    /// <param name = "startFormat">The first format to try, or null to start with the richest one; formats before it are not tried.</param>
    /// <param name = "richOnly">Whether the plain text formats are left to the caller, which filters text for the destination.</param>
    /// <returns>Whether a representation was inserted.</returns>
    internal static bool TryLoadSelection(TextRange range, IDataObject data, string? startFormat = null, bool richOnly = false)
    {
        ArgumentNullException.ThrowIfNull(data);
        var started = startFormat is null;
        foreach (var format in PasteFormats)
        {
            started |= format == startFormat;
            if (richOnly && (format == DataFormats.UnicodeText || format == DataFormats.Text))
            {
                continue;
            }

            if (started && data.GetDataPresent(format, false) && TryLoadFormat(range, data, format))
            {
                return true;
            }
        }

        return (started || startFormat == DataFormats.Bitmap) && TryLoadImage(range, data);
    }

    /// <summary>Gets the format paste applies by default.</summary>
    /// <param name = "data">The clipboard representations.</param>
    /// <param name = "acceptsRichContent">Whether the destination takes formatted content.</param>
    /// <returns>The format name, or an empty string when nothing recognizable is present.</returns>
    internal static string GetPasteApplyFormat(IDataObject data, bool acceptsRichContent)
    {
        ArgumentNullException.ThrowIfNull(data);
        foreach (var format in PasteFormats)
        {
            var rich = format != DataFormats.UnicodeText && format != DataFormats.Text;
            if ((acceptsRichContent || !rich) && data.GetDataPresent(format, false))
            {
                return format;
            }
        }

        return acceptsRichContent && data.GetDataPresent(DataFormats.Bitmap, true) ? DataFormats.Bitmap : string.Empty;
    }

    /// <summary>Writes the HTML representation of a copied range, with tables and lists where the HTML writer supports the content and as plain paragraphs of text where it does not.</summary>
    /// <param name="cells">The copied cells as a table, or null when the range is not a table cell range.</param>
    /// <param name="document">The document.</param>
    /// <param name="offset">The first UTF-16 offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <returns>The HTML.</returns>
    private static string WriteHtml(FlowDocument? cells, FlowDocument document, int offset, int length)
    {
        try
        {
            return Encoding.UTF8.GetString(RichHtmlCodec.Write(GetRichSource(cells, document, offset, length)));
        }
        catch (NotSupportedException)
        {
            var text = cells is null ? document.ExtractRange(offset, length) : TextEditorTables.CreateTextFragment(cells);
            return Encoding.UTF8.GetString(RichHtmlCodec.Write(text));
        }
    }

    /// <summary>Adds the plain text formats, which WPF adds only for a range that has text.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="text">The text of the range.</param>
    /// <param name="confirm">Asks whether a format may be added, or null.</param>
    private static void AddTextFormats(DataObject data, string text, Func<IDataObject, string, bool>? confirm)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (Allowed(data, DataFormats.Text, confirm))
        {
            data.SetData(DataFormats.Text, text, true);
        }

        if (Allowed(data, DataFormats.UnicodeText, confirm))
        {
            data.SetData(DataFormats.UnicodeText, text, true);
        }
    }

    /// <summary>Adds the XAML package of content with images, which WPF creates only when the content needs a container for its images.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="source">The content of the range.</param>
    /// <param name="confirm">Asks whether a format may be added, or null.</param>
    private static void AddXamlPackage(DataObject data, FlowDocument source, Func<IDataObject, string, bool>? confirm)
    {
        if (Allowed(data, DataFormats.XamlPackage, confirm) && RichXamlPackageCodec.WriteIfImages(source) is { } package)
        {
            data.SetData(DataFormats.XamlPackage, package, false);
        }
    }

    /// <summary>Adds the bitmap of a selection that is one image, as WPF adds a CF_BITMAP for it.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="document">The document.</param>
    /// <param name="offset">The offset of the one object of the range.</param>
    /// <param name="confirm">Asks whether a format may be added, or null.</param>
    private static void AddBitmap(DataObject data, FlowDocument document, int offset, Func<IDataObject, string, bool>? confirm)
    {
        if (GetSelectedImage(document, offset) is { } image && Allowed(data, DataFormats.Bitmap, confirm))
        {
            data.SetImage(image);
        }
    }

    /// <summary>Tells whether a range holds an image with a bitmap, which is what gives a copy a XAML package.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The first UTF-16 offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <returns>Whether an image with a bitmap lies in the range.</returns>
    private static bool HasImage(FlowDocument document, int offset, int length)
    {
        var segments = document.GetSegments();
        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (segment.Start >= offset + length)
            {
                break;
            }

            if (segment.Start + segment.Text.Length > offset && GetBitmap(segment.Element) is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the bitmap of the image that a container holds.</summary>
    /// <param name="element">The element of a segment.</param>
    /// <returns>The bitmap, or null when the element is not a container of an image with a bitmap.</returns>
    private static BitmapSource? GetBitmap(TextElement element)
    {
        var child = element switch
        {
            InlineUIContainer inline => inline.Child,
            BlockUIContainer block => block.Child,
            _ => null,
        };
        return child is Image { Source: BitmapSource bitmap } ? bitmap : null;
    }

    /// <summary>Gets the bitmap of the selected image, when the range holds nothing else (TextSelection.GetUIElementSelected).</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The first UTF-16 offset of the range, which holds one embedded object.</param>
    /// <returns>The bitmap, or null when the object is not an image with a bitmap.</returns>
    private static BitmapSource? GetSelectedImage(FlowDocument document, int offset)
    {
        var segments = document.GetSegments();
        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (segment.Start > offset)
            {
                break;
            }

            if (segment.Start == offset)
            {
                return GetBitmap(segment.Element);
            }
        }

        return null;
    }

    /// <summary>Gets the content that the writers of the formats with tables and lists write for a copied range.</summary>
    /// <param name="cells">The copied cells as a table, or null when the range is not a table cell range.</param>
    /// <param name="document">The document.</param>
    /// <param name="offset">The first UTF-16 offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <returns>The content.</returns>
    private static FlowDocument GetRichSource(FlowDocument? cells, FlowDocument document, int offset, int length) =>
        cells ?? document.ExtractRange(offset, length, preserveLists: true);

    /// <summary>Loads one representation, reporting a failure to parse it instead of throwing.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "data">The clipboard representations.</param>
    /// <param name = "format">The format to read.</param>
    /// <returns>Whether the representation was inserted.</returns>
    private static bool TryLoadFormat(TextRange range, IDataObject data, string format)
    {
        try
        {
            var bytes = data.GetData(format, false) switch
            {
                byte[] payload => payload,
                string text => Encoding.UTF8.GetBytes(text),
                Stream source => ReadBounded(source),
                _ => null,
            };
            if (bytes is null)
            {
                return false;
            }

            using var stream = new MemoryStream(bytes, false);
            Load(range, stream, format, true);
            return true;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return false;
        }
    }

    /// <summary>Inserts a bitmap representation as an inline image.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "data">The clipboard representations.</param>
    /// <returns>Whether an image was inserted.</returns>
    private static bool TryLoadImage(TextRange range, IDataObject data)
    {
        try
        {
            if (!data.GetDataPresent(DataFormats.Bitmap, true))
            {
                return false;
            }

            var image = data.GetData(DataFormats.Bitmap, true) switch
            {
                BitmapSource bitmap => bitmap,
                byte[] encoded => BitmapSource.Decode(encoded),
                Stream source => BitmapSource.Decode(ReadBounded(source)),
                _ => null,
            };
            if (image is null)
            {
                return false;
            }

            var fragment = new FlowDocument(new Paragraph(new InlineUIContainer(new Image { Source = image })));
            fragment.FragmentLength = 1;
            range.ReplaceFragment(fragment);
            return true;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return false;
        }
    }

    /// <summary>Asks whether a format may be added.</summary>
    /// <param name = "data">The data object.</param>
    /// <param name = "format">The format.</param>
    /// <param name = "confirm">The confirmation, or null to allow.</param>
    /// <returns>Whether the format is added.</returns>
    private static bool Allowed(IDataObject data, string format, Func<IDataObject, string, bool>? confirm) => confirm is null || confirm(data, format);

    /// <summary>Tells a failure to read foreign content from a failure of the process itself.</summary>
    /// <param name = "exception">The exception.</param>
    /// <returns>Whether paste can go on with the next format.</returns>
    private static bool IsRecoverable(Exception exception) => exception is not (OutOfMemoryException or StackOverflowException or AccessViolationException or ThreadAbortException);

    /// <summary>Extracts the content a save writes.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "preserveTextElements">Whether custom text element types are kept; a complete document is then written as it is.</param>
    /// <returns>The document to serialize.</returns>
    private static FlowDocument ExtractFragment(TextRange range, string format, bool preserveTextElements)
    {
        if (TextEditorTables.ExtractCells(range) is { } cells)
        {
            return cells;
        }

        var document = range.Start.Document;
        var length = range.End.Utf16Offset - range.Start.Utf16Offset;
        var xaml = format == DataFormats.Xaml || format == DataFormats.XamlPackage;
        var whole = preserveTextElements && xaml && range.Start.Utf16Offset == 0 && length == document.PlainText.Length;
        return whole ? document : document.ExtractRange(range.Start.Utf16Offset, length, true);
    }

    /// <summary>Parses native plain-text stream lines without normalizing literal carriage returns.</summary>
    /// <param name="text">The decoded stream text.</param>
    /// <returns>The physical paragraph fragment.</returns>
    private static FlowDocument ReadPlainText(string text)
    {
        var document = new FlowDocument();
        if (text.Length == 0)
        {
            return document;
        }

        var lines = text.Split('\n');
        var count = lines.Length - (text.EndsWith('\n') ? 1 : 0);
        for (var index = 0; index < count; index++)
        {
            var line = lines[index];
            if (index < lines.Length - 1 && line.EndsWith('\r'))
            {
                line = line[..^1];
            }

            var paragraph = new Paragraph();
            if (line.Length != 0)
            {
                paragraph.Inlines.Add(new Run(line));
            }

            document.Blocks.Add(paragraph);
        }

        return document;
    }

    /// <summary>Decodes text with byte-order-mark detection.</summary>
    /// <param name = "bytes">The text payload.</param>
    /// <returns>The Unicode text.</returns>
    private static string DecodeText(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, false);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    /// <summary>Rejects unsupported representations.</summary>
    /// <param name = "format">The requested format.</param>
    private static void EnsureSupported(string format)
    {
        if (IsSupported(format))
        {
            return;
        }

        throw new ArgumentException("The document format is not supported.", nameof(format));
    }

    /// <summary>Decodes a rich representation.</summary>
    /// <param name = "bytes">The payload.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "tolerantHtml">Whether HTML is read leniently.</param>
    /// <returns>The parsed content.</returns>
    private static FlowDocument Read(byte[] bytes, string format, bool tolerantHtml)
    {
        if (format == DataFormats.Rtf)
        {
            return RichRtfCodec.Read(bytes);
        }

        if (format == DataFormats.Html)
        {
            return tolerantHtml ? RichHtmlCodec.ReadTolerant(bytes) : RichHtmlCodec.Read(bytes);
        }

        return format == DataFormats.XamlPackage ? RichXamlPackageCodec.Read(bytes) : RichXamlCodec.Read(DecodeText(bytes));
    }

    /// <summary>Encodes a typed fragment.</summary>
    /// <param name = "fragment">The content.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "text">The exact selected plain text.</param>
    /// <param name = "preserveTextElements">Whether custom text element types keep their own name.</param>
    /// <returns>The encoded representation.</returns>
    private static byte[] Write(FlowDocument fragment, string format, string text, bool preserveTextElements)
    {
        if (format == DataFormats.Text || format == DataFormats.UnicodeText)
        {
            return Encoding.UTF8.GetBytes(text);
        }

        if (format == DataFormats.Rtf)
        {
            return RichRtfCodec.Write(fragment);
        }

        if (format == DataFormats.Html)
        {
            return RichHtmlCodec.Write(fragment);
        }

        return format == DataFormats.XamlPackage ? RichXamlPackageCodec.Write(fragment, preserveTextElements) : Encoding.UTF8.GetBytes(RichXamlCodec.Write(fragment, null, preserveTextElements));
    }
}
