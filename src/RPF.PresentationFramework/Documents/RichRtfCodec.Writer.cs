// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>The byte length of a bitmap file header that is removed before a device-independent bitmap is written.</summary>
    private const int WriterBitmapFileHeaderLength = 14;

    /// <summary>Serializes a flow fragment as Windows-1252 RTF with Unicode escapes.</summary>
    /// <param name = "document">The flow fragment to serialize.</param>
    /// <returns>The encoded RTF bytes.</returns>
    internal static byte[] Write(FlowDocument document)
    {
        var context = new WriterContext();
        Collect(document, context, null, 0);
        var output = new StringBuilder(@"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl");
        for (var index = 0; index < context.Fonts.Count; index++)
        {
            _ = output.Append("{\\f").Append(index).Append("\\fnil ");
            Escape(output, context.Fonts[index]);
            _ = output.Append(";}");
        }

        _ = output.Append(@"}{\colortbl;");
        foreach (var color in context.Colors)
        {
            _ = output.Append("\\red").Append(color.R).Append("\\green").Append(color.G).Append("\\blue").Append(color.B).Append(';');
        }

        _ = output.Append('}');
        WriteListTables(output, context);
        context.Remaining = document.FragmentLength ?? int.MaxValue;
        foreach (var block in document.Blocks)
        {
            WriteBlock(output, block, context, 0);
        }

        _ = output.Append('}');
        if (output.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The RTF exceeds the size limit.");
        }

        return Encoding.ASCII.GetBytes(output.ToString());
    }

    /// <summary>Collects unique font families, solid colors and list definitions used by the fragment.</summary>
    /// <param name = "element">The element being inspected.</param>
    /// <param name = "context">The writer state receiving the tables.</param>
    /// <param name = "owner">The list definition of the enclosing list, if any.</param>
    /// <param name = "depth">The nesting level of the enclosing list.</param>
    private static void Collect(TextElement element, WriterContext context, WriterList? owner, int depth)
    {
        if (!context.Fonts.Contains(element.FontFamily.Source))
        {
            context.Fonts.Add(element.FontFamily.Source);
        }

        foreach (var brush in new[]
        {
            element.Foreground,
            element.Background,
            (element as TableCell)?.BorderBrush
        }

        )
        {
            context.AddColor(brush);
        }

        if (element is List list)
        {
            depth = owner is null ? 0 : depth + 1;
            owner ??= context.AddList();
            owner.Define(depth, list);
            context.Lists[list] = new(owner, depth);
        }

        foreach (var child in element.Children)
        {
            Collect(child, context, owner, depth);
        }
    }

    /// <summary>Writes text with escaped delimiters and Unicode characters.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "text">The text to process.</param>
    private static void Escape(StringBuilder output, string text)
    {
        foreach (var character in text)
        {
            if (character is '\\' or '{' or '}')
            {
                _ = output.Append('\\').Append(character);
            }
            else if (character == '\t')
            {
                _ = output.Append(@"\tab ");
            }
            else if (character == '\n')
            {
                _ = output.Append(@"\line ");
            }
            else if (character != '\r')
            {
                if (character is >= ' ' and <= '~')
                {
                    _ = output.Append(character);
                }
                else
                {
                    _ = output.Append("\\u").Append(unchecked((short)character).ToString(CultureInfo.InvariantCulture)).Append('?');
                }
            }
        }
    }

    /// <summary>Checks whether an inline has the requested decoration.</summary>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "location">The requested decoration location.</param>
    /// <returns>Whether the requested condition holds.</returns>
    private static bool HasDecoration(Inline inline, TextDecorationLocation location)
    {
        if (inline.TextDecorations is not { } decorations)
        {
            return false;
        }

        foreach (var decoration in decorations)
        {
            if (decoration.Location == location)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Identifies the picture control word for PNG or JPEG data.</summary>
    /// <param name = "bytes">The encoded image bytes.</param>
    /// <returns>The picture control word, or null when the bytes need PNG transcoding.</returns>
    private static string? PictureFormat(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<byte> pngSignature = [PngSignatureFirstByte, PngSignatureSecondByte, PngSignatureThirdByte, PngSignatureFourthByte];
        ReadOnlySpan<byte> jpegSignature = [JpegMarkerPrefix, JpegStartOfImage];
        return bytes.StartsWith(pngSignature) switch
        {
            true => "pngblip",
            false when bytes.StartsWith(jpegSignature) => "jpegblip",
            _ => null
        };
    }

    /// <summary>Writes the character formatting for an inline group.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "context">The writer state.</param>
    private static void WriteFormatting(StringBuilder output, Inline inline, WriterContext context)
    {
        _ = output.Append("\\f").Append(context.Fonts.IndexOf(inline.FontFamily.Source)).Append("\\fs").Append(Math.Round(inline.FontSize * HalfPointsPerDip).ToString(CultureInfo.InvariantCulture));
        _ = output.Append(inline.FontWeight.ToOpenTypeWeight() >= SemiboldOpenTypeWeight ? @"\b" : @"\b0").Append(inline.FontStyle == FontStyles.Normal ? @"\i0" : @"\i");
        _ = output.Append(HasDecoration(inline, TextDecorationLocation.Underline) ? @"\ul" : @"\ul0");
        _ = output.Append(HasDecoration(inline, TextDecorationLocation.Strikethrough) ? @"\strike" : @"\strike0");
        if (inline.BaselineAlignment == BaselineAlignment.Subscript)
        {
            _ = output.Append(@"\sub");
        }
        else if (inline.BaselineAlignment == BaselineAlignment.Superscript)
        {
            _ = output.Append(@"\super");
        }

        if (inline.Foreground is SolidColorBrush foreground)
        {
            _ = output.Append("\\cf").Append(context.Colors.IndexOf(foreground.Color) + 1);
        }

        if (inline.Background is SolidColorBrush background)
        {
            _ = output.Append("\\highlight").Append(context.Colors.IndexOf(background.Color) + 1);
        }

        _ = output.Append(' ');
    }

    /// <summary>Writes one formatted inline under the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "context">The writer state.</param>
    private static void WriteInline(StringBuilder output, Inline inline, WriterContext context)
    {
        if (context.Remaining == 0)
        {
            return;
        }

        _ = output.Append('{');
        WriteFormatting(output, inline, context);
        WriteInlineContent(output, inline, context);
        _ = output.Append('}');
    }

    /// <summary>Writes supported text, spans, navigation, and images.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "context">The writer state.</param>
    private static void WriteInlineContent(StringBuilder output, Inline inline, WriterContext context)
    {
        if (inline is Run run)
        {
            WriteRunContent(output, run, context);
            return;
        }

        if (inline is LineBreak)
        {
            WriteLineBreak(output, context);
            return;
        }

        if (inline is Hyperlink link)
        {
            _ = output.Append(@"{\field{\*\fldinst HYPERLINK """);
            Escape(output, RichXamlCodec.ReadNavigationUri(link.NavigateUri?.OriginalString ?? string.Empty).OriginalString.Replace("\"", "%22", StringComparison.Ordinal));
            _ = output.Append(@"""}{\fldrslt ");
            foreach (var child in link.Inlines)
            {
                WriteInline(output, child, context);
            }

            _ = output.Append("}}");
            return;
        }

        if (inline is Span span)
        {
            foreach (var child in span.Inlines)
            {
                WriteInline(output, child, context);
            }

            return;
        }

        if (!WriteObject(output, inline, context))
        {
            throw new NotSupportedException("This inline cannot be represented by RTF.");
        }
    }

    /// <summary>Writes a figure, a picture, or an empty inline container, which writes nothing.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="inline">The inline.</param>
    /// <param name="context">The writer state.</param>
    /// <returns>True when the inline is one of these.</returns>
    private static bool WriteObject(StringBuilder output, Inline inline, WriterContext context)
    {
        if (inline is AnchoredBlock anchored)
        {
            WriteFigure(output, anchored, context);
        }
        else if (inline is InlineUIContainer { Child: Image { Source: BitmapSource bitmap } image })
        {
            context.Remaining--;
            WritePicture(output, bitmap, image);
        }
        else if (inline is not InlineUIContainer { Child: null })
        {
            return false;
        }

        return true;
    }

    /// <summary>Writes the paragraphs of a floater or figure as inline text, with a line break between them, as RTF has no anchored blocks.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="figure">The floater or figure.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteFigure(StringBuilder output, AnchoredBlock figure, WriterContext context)
    {
        var first = true;
        foreach (var block in figure.Blocks)
        {
            if (block is not Paragraph paragraph)
            {
                continue;
            }

            if (!first)
            {
                WriteLineBreak(output, context);
            }

            first = false;
            foreach (var child in paragraph.Inlines)
            {
                WriteInline(output, child, context);
            }
        }
    }

    /// <summary>Writes a physical prefix followed by any retained nested shell.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="run">The physical shell.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteRunContent(StringBuilder output, Run run, WriterContext context)
    {
        var count = Math.Min(context.Remaining, run.PhysicalText.Length);
        Escape(output, run.PhysicalText[..count]);
        context.Remaining -= count;
        if (run.EditingSplitChild is not { } child)
        {
            return;
        }

        WriteInline(output, child, context);
    }

    /// <summary>Writes a complete line break within the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "context">The writer state.</param>
    private static void WriteLineBreak(StringBuilder output, WriterContext context)
    {
        if (context.Remaining < ParagraphBreakLength)
        {
            return;
        }

        _ = output.Append(@"\line ");
        context.Remaining -= ParagraphBreakLength;
    }

    /// <summary>Checks whether encoded image data is a bitmap file with a file header.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>True when the data starts with the bitmap file signature and is longer than the file header.</returns>
    private static bool IsBitmapFile(byte[] bytes) => bytes.Length > WriterBitmapFileHeaderLength && bytes[0] == (byte)'B' && bytes[1] == (byte)'M';

    /// <summary>
    /// Writes an encoded image and its display dimensions: PNG and JPEG data as they are and every other format converted to PNG, as WPF does.
    /// Without a registered PNG encoder a bitmap file is written as a device-independent bitmap instead.
    /// </summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "bitmap">The bitmap value.</param>
    /// <param name = "image">The image value.</param>
    private static void WritePicture(StringBuilder output, BitmapSource bitmap, Image image)
    {
        var bytes = bitmap.GetEncodedBytes();
        var format = PictureFormat(bytes);
        if (format is null && Media.ImageServices.PngEncoder is null && IsBitmapFile(bytes))
        {
            bytes = bytes[WriterBitmapFileHeaderLength..];
            format = "dibitmap0";
        }
        else if (format is null)
        {
            bytes = RichImageCodec.WritePng(bitmap);
            format = PictureFormat(bytes)
                ?? throw new FormatException("The PNG encoder returned an unsupported image format.");
        }

        _ = output.Append("{\\pict\\").Append(format).Append("\\picw").Append(bitmap.PixelWidth).Append("\\pich").Append(bitmap.PixelHeight);
        var width = double.IsFinite(image.Width) ? image.Width : bitmap.Width;
        var height = double.IsFinite(image.Height) ? image.Height : bitmap.Height;
        _ = output.Append("\\picwgoal").Append(Math.Round(width * TwipsPerDip).ToString(CultureInfo.InvariantCulture));
        _ = output.Append("\\pichgoal").Append(Math.Round(height * TwipsPerDip).ToString(CultureInfo.InvariantCulture));
        _ = output.Append(' ').Append(Convert.ToHexString(bytes)).Append('}');
    }
}
