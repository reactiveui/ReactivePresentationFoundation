// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Documents;

/// <summary>Coordinates bounded flow-document stream and clipboard representations.</summary>
internal static class RichDocumentFormats
{
    /// <summary>The bounded stream transfer buffer length.</summary>
    private const int StreamBufferLength = 8_192;

    /// <summary>Creates independently owned clipboard representations of the selection.</summary>
    /// <param name = "range">The selection.</param>
    /// <returns>The data object.</returns>
    internal static IDataObject CopySelection(TextRange range)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, range.Text, true);
        data.SetData(DataFormats.Text, range.Text, true);
        var fragment = range.Start.Document.ExtractRange(range.Start.Utf16Offset, range.End.Utf16Offset - range.Start.Utf16Offset);
        data.SetData(DataFormats.Html, Encoding.UTF8.GetString(RichHtmlCodec.Write(fragment)), false);
        var xamlFragment = range.Start.Document.ExtractRange(range.Start.Utf16Offset, range.End.Utf16Offset - range.Start.Utf16Offset, preserveLists: true);
        data.SetData(DataFormats.Rtf, Encoding.UTF8.GetString(RichRtfCodec.Write(xamlFragment)), false);
        data.SetData(DataFormats.XamlPackage, RichXamlPackageCodec.Write(xamlFragment), false);
        data.SetData(DataFormats.Xaml, RichXamlCodec.Write(xamlFragment), false);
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
    internal static void Load(TextRange range, Stream stream, string format)
    {
        ArgumentNullException.ThrowIfNull(stream);
        EnsureSupported(format);
        var bytes = ReadBounded(stream);
        if (format == DataFormats.Text || format == DataFormats.UnicodeText)
        {
            range.ReplaceFragment(ReadPlainText(DecodeText(bytes)));
        }
        else
        {
            range.ReplaceFragment(Read(bytes, format));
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

    /// <summary>Reads the most expressive explicitly advertised clipboard representation.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "data">The clipboard representations.</param>
    /// <returns>Whether a supported representation was found.</returns>
    internal static bool TryLoadSelection(TextRange range, IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        foreach (var format in new[]
        {
            DataFormats.XamlPackage,
            DataFormats.Xaml,
            DataFormats.Rtf,
            DataFormats.Html,
            DataFormats.UnicodeText,
            DataFormats.Text
        }

        )
        {
            if (!data.GetDataPresent(format, false))
            {
                continue;
            }

            var value = data.GetData(format, false);
            var bytes = value switch
            {
                byte[] payload => payload,
                string text => Encoding.UTF8.GetBytes(text),
                Stream source => ReadBounded(source),
                _ => throw new FormatException("The clipboard representation must be text, bytes, or a readable stream."),
            };
            using var stream = new MemoryStream(bytes, false);
            Load(range, stream, format);
            return true;
        }

        if (!data.GetDataPresent(DataFormats.Bitmap, false))
        {
            return false;
        }

        var image = data.GetData(DataFormats.Bitmap, false) switch
        {
            System.Windows.Media.Imaging.BitmapSource bitmap => bitmap,
            byte[] encoded => System.Windows.Media.Imaging.BitmapSource.Decode(encoded),
            Stream source => System.Windows.Media.Imaging.BitmapSource.Decode(ReadBounded(source)),
            _ => throw new FormatException("The clipboard image must be a bitmap snapshot or encoded image bytes."),
        };
        var fragment = new FlowDocument(new Paragraph(new InlineUIContainer(new Image { Source = image })));
        fragment.FragmentLength = 1;
        range.ReplaceFragment(fragment);
        return true;
    }

    /// <summary>Extracts the content a save writes.</summary>
    /// <param name = "range">The selection.</param>
    /// <param name = "format">The format name.</param>
    /// <param name = "preserveTextElements">Whether custom text element types are kept; a complete document is then written as it is.</param>
    /// <returns>The document to serialize.</returns>
    private static FlowDocument ExtractFragment(TextRange range, string format, bool preserveTextElements)
    {
        var document = range.Start.Document;
        var length = range.End.Utf16Offset - range.Start.Utf16Offset;
        var xaml = format == DataFormats.Xaml || format == DataFormats.XamlPackage;
        var whole = preserveTextElements && xaml && range.Start.Utf16Offset == 0 && length == document.PlainText.Length;
        return whole ? document : document.ExtractRange(range.Start.Utf16Offset, length, format != DataFormats.Html);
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
    /// <returns>The parsed content.</returns>
    private static FlowDocument Read(byte[] bytes, string format)
    {
        if (format == DataFormats.Rtf)
        {
            return RichRtfCodec.Read(bytes);
        }

        if (format == DataFormats.Html)
        {
            return RichHtmlCodec.Read(bytes);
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
