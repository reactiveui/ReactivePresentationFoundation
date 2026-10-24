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
    /// <summary>Counts the UTF-16 units in a paragraph separator.</summary>
    private const int ParagraphBreakLength = 2;

    /// <summary>Counts hexadecimal digits in one escaped byte.</summary>
    private const int HexEscapeDigits = 2;

    /// <summary>Converts RTF half-points to device-independent pixels.</summary>
    private const double HalfPointsPerDip = 1.5;

    /// <summary>Converts device-independent pixels to twips.</summary>
    private const double TwipsPerDip = 15;

    /// <summary>Specifies the default font size in device-independent pixels.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>Bounds fallback bytes following a Unicode escape.</summary>
    private const int MaximumUnicodeFallback = 32;

    /// <summary>Identifies the supported legacy character encoding.</summary>
    private const int Windows1252CodePage = 1_252;

    /// <summary>Bounds one unsigned byte.</summary>
    private const int ByteMaximum = 255;

    /// <summary>Counts bits in an encoded byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Identifies the first nonidentity Windows-1252 byte.</summary>
    private const int Windows1252FirstSpecialByte = 128;

    /// <summary>Identifies the last nonidentity Windows-1252 byte.</summary>
    private const int Windows1252LastSpecialByte = 159;

    /// <summary>Identifies weights serialized as bold.</summary>
    private const int SemiboldOpenTypeWeight = 600;

    /// <summary>Identifies the first PNG signature byte.</summary>
    private const byte PngSignatureFirstByte = 137;

    /// <summary>Identifies the PNG signature letter P.</summary>
    private const byte PngSignatureSecondByte = 80;

    /// <summary>Identifies the PNG signature letter N.</summary>
    private const byte PngSignatureThirdByte = 78;

    /// <summary>Identifies the PNG signature letter G.</summary>
    private const byte PngSignatureFourthByte = 71;

    /// <summary>Identifies a JPEG marker prefix.</summary>
    private const byte JpegMarkerPrefix = 255;

    /// <summary>Identifies the JPEG start-of-image marker.</summary>
    private const byte JpegStartOfImage = 216;

    /// <summary>Identifies the JPEG end-of-image marker.</summary>
    private const byte JpegEndOfImage = 217;

    /// <summary>Identifies the JPEG start-of-scan marker.</summary>
    private const byte JpegStartOfScan = 218;

    /// <summary>Identifies the first JPEG restart marker.</summary>
    private const byte JpegFirstRestart = 208;

    /// <summary>Identifies the last JPEG restart marker.</summary>
    private const byte JpegLastRestart = 215;

    /// <summary>Identifies the first JPEG frame marker.</summary>
    private const byte JpegFirstFrame = 192;

    /// <summary>Identifies the last JPEG frame marker.</summary>
    private const byte JpegLastFrame = 207;

    /// <summary>Identifies the JPEG Huffman table marker.</summary>
    private const byte JpegHuffmanTable = 196;

    /// <summary>Identifies the JPEG extension marker.</summary>
    private const byte JpegExtension = 200;

    /// <summary>Identifies the JPEG arithmetic table marker.</summary>
    private const byte JpegArithmeticTable = 204;

    /// <summary>Counts bytes in a JPEG segment length.</summary>
    private const int JpegWordLength = 2;

    /// <summary>Requires enough bytes for JPEG signature and first marker.</summary>
    private const int JpegMinimumSignatureLength = 4;

    /// <summary>Requires a complete JPEG frame metadata header.</summary>
    private const int JpegMinimumFrameLength = 8;

    /// <summary>Locates frame height relative to segment length.</summary>
    private const int JpegHeightOffset = 3;

    /// <summary>Locates frame width relative to segment length.</summary>
    private const int JpegWidthOffset = 5;

    /// <summary>Bounds either decoded image dimension.</summary>
    private const int MaximumImageDimension = 32_768;

    /// <summary>Bounds the decoded pixel count.</summary>
    private const long MaximumImagePixels = 67_108_864;

    /// <summary>Deserializes a bounded RTF fragment.</summary>
    /// <param name = "input">The bounded encoded RTF input.</param>
    /// <returns>The decoded flow fragment.</returns>
    internal static FlowDocument Read(ReadOnlySpan<byte> input)
    {
        if (input.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The RTF exceeds the size limit.");
        }

        var parser = new Grammar(Encoding.Latin1.GetString(input));
        var group = parser.Parse();
        if (group.Items.Count == 0 || group.Items[0] is not Control { Name: "rtf", Value: 1 })
        {
            throw new FormatException("The RTF header is invalid.");
        }

        return new Reader().Read(group);
    }

    /// <summary>Serializes a flow fragment as Windows-1252 RTF with Unicode escapes.</summary>
    /// <param name = "document">The flow fragment to serialize.</param>
    /// <returns>The encoded RTF bytes.</returns>
    internal static byte[] Write(FlowDocument document)
    {
        var fonts = new List<string>();
        var colors = new List<Color>();
        Collect(document, fonts, colors);
        var output = new StringBuilder(@"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl");
        for (var index = 0; index < fonts.Count; index++)
        {
            _ = output.Append("{\\f").Append(index).Append("\\fnil ");
            Escape(output, fonts[index]);
            _ = output.Append(";}");
        }

        _ = output.Append(@"}{\colortbl;");
        foreach (var color in colors)
        {
            _ = output.Append("\\red").Append(color.R).Append("\\green").Append(color.G).Append("\\blue").Append(color.B).Append(';');
        }

        _ = output.Append('}');
        var remaining = document.FragmentLength ?? int.MaxValue;
        foreach (var block in document.Blocks)
        {
            WriteBlock(output, block, fonts, colors, ref remaining);
        }

        _ = output.Append('}');
        if (output.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The RTF exceeds the size limit.");
        }

        return Encoding.ASCII.GetBytes(output.ToString());
    }

    /// <summary>Collects unique font families and solid colors used by the fragment.</summary>
    /// <param name = "element">The element being inspected.</param>
    /// <param name = "fonts">The unique font family table.</param>
    /// <param name = "colors">The unique color table.</param>
    private static void Collect(TextElement element, List<string> fonts, List<Color> colors)
    {
        if (!fonts.Contains(element.FontFamily.Source))
        {
            fonts.Add(element.FontFamily.Source);
        }

        foreach (var brush in new[]
        {
            element.Foreground,
            element.Background
        }

        )
        {
            if (brush is SolidColorBrush solid && !colors.Contains(solid.Color))
            {
                colors.Add(solid.Color);
            }
            else if (brush is not null and not SolidColorBrush)
            {
                throw new NotSupportedException("RTF requires solid color brushes.");
            }
        }

        foreach (var child in element.Children)
        {
            Collect(child, fonts, colors);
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

    /// <summary>Writes paragraphs and section contents under the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "block">The block being serialized.</param>
    /// <param name = "fonts">The unique font family table.</param>
    /// <param name = "colors">The unique color table.</param>
    /// <param name = "remaining">The remaining selected fragment units.</param>
    private static void WriteBlock(StringBuilder output, Block block, List<string> fonts, List<Color> colors, ref int remaining)
    {
        if (block is Section section)
        {
            foreach (var child in section.Blocks)
            {
                WriteBlock(output, child, fonts, colors, ref remaining);
            }
        }
        else if (block is Paragraph paragraph)
        {
            _ = output.Append(@"{\pard").Append(paragraph.TextAlignment switch
            {
                TextAlignment.Center => @"\qc",
                TextAlignment.Right => @"\qr",
                TextAlignment.Justify => @"\qj",
                _ => @"\ql"
            }).Append(' ');
            foreach (var inline in paragraph.Inlines)
            {
                WriteInline(output, inline, fonts, colors, ref remaining);
            }

            if (remaining >= ParagraphBreakLength)
            {
                _ = output.Append(@"\par");
                remaining -= ParagraphBreakLength;
            }

            _ = output.Append('}');
        }
        else
        {
            throw new NotSupportedException("RTF tables and lists are not supported.");
        }
    }

    /// <summary>Writes the character formatting for an inline group.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "fonts">The unique font family table.</param>
    /// <param name = "colors">The unique color table.</param>
    private static void WriteFormatting(StringBuilder output, Inline inline, List<string> fonts, List<Color> colors)
    {
        _ = output.Append("\\f").Append(fonts.IndexOf(inline.FontFamily.Source)).Append("\\fs").Append(Math.Round(inline.FontSize * HalfPointsPerDip).ToString(CultureInfo.InvariantCulture));
        _ = output.Append(inline.FontWeight.ToOpenTypeWeight() >= SemiboldOpenTypeWeight ? @"\b" : @"\b0").Append(inline.FontStyle == FontStyles.Normal ? @"\i0" : @"\i");
        _ = output.Append(HasDecoration(inline, TextDecorationLocation.Underline) ? @"\ul" : @"\ul0");
        _ = output.Append(HasDecoration(inline, TextDecorationLocation.Strikethrough) ? @"\strike" : @"\strike0");
        if (inline.Foreground is SolidColorBrush foreground)
        {
            _ = output.Append("\\cf").Append(colors.IndexOf(foreground.Color) + 1);
        }

        if (inline.Background is SolidColorBrush background)
        {
            _ = output.Append("\\highlight").Append(colors.IndexOf(background.Color) + 1);
        }

        _ = output.Append(' ');
    }

    /// <summary>Writes one formatted inline under the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "fonts">The unique font family table.</param>
    /// <param name = "colors">The unique color table.</param>
    /// <param name = "remaining">The remaining selected fragment units.</param>
    private static void WriteInline(StringBuilder output, Inline inline, List<string> fonts, List<Color> colors, ref int remaining)
    {
        if (remaining == 0)
        {
            return;
        }

        _ = output.Append('{');
        WriteFormatting(output, inline, fonts, colors);
        WriteInlineContent(output, inline, fonts, colors, ref remaining);
        _ = output.Append('}');
    }

    /// <summary>Writes supported text, spans, navigation, and images.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "inline">The formatted inline.</param>
    /// <param name = "fonts">The unique font family table.</param>
    /// <param name = "colors">The unique color table.</param>
    /// <param name = "remaining">The remaining selected fragment units.</param>
    private static void WriteInlineContent(StringBuilder output, Inline inline, List<string> fonts, List<Color> colors, ref int remaining)
    {
        if (inline is Run run)
        {
            WriteRunContent(output, run, fonts, colors, ref remaining);
            return;
        }

        if (inline is LineBreak)
        {
            WriteLineBreak(output, ref remaining);
            return;
        }

        if (inline is Hyperlink link)
        {
            _ = output.Append(@"{\field{\*\fldinst HYPERLINK """);
            Escape(output, RichXamlCodec.ReadNavigationUri(link.NavigateUri?.OriginalString ?? string.Empty).OriginalString.Replace("\"", "%22", StringComparison.Ordinal));
            _ = output.Append(@"""}{\fldrslt ");
            foreach (var child in link.Inlines)
            {
                WriteInline(output, child, fonts, colors, ref remaining);
            }

            _ = output.Append("}}");
            return;
        }

        if (inline is Span span)
        {
            foreach (var child in span.Inlines)
            {
                WriteInline(output, child, fonts, colors, ref remaining);
            }

            return;
        }

        if (inline is InlineUIContainer { Child: Image { Source: BitmapSource bitmap } image })
        {
            remaining--;
            WritePicture(output, bitmap, image);
            return;
        }

        throw new NotSupportedException("This inline cannot be represented by RTF.");
    }

    /// <summary>Writes a physical prefix followed by any retained nested shell.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="run">The physical shell.</param>
    /// <param name="fonts">The unique font family table.</param>
    /// <param name="colors">The unique color table.</param>
    /// <param name="remaining">The remaining selected fragment units.</param>
    private static void WriteRunContent(StringBuilder output, Run run, List<string> fonts, List<Color> colors, ref int remaining)
    {
        var count = Math.Min(remaining, run.PhysicalText.Length);
        Escape(output, run.PhysicalText[..count]);
        remaining -= count;
        if (run.EditingSplitChild is not { } child)
        {
            return;
        }

        WriteInline(output, child, fonts, colors, ref remaining);
    }

    /// <summary>Writes a complete line break within the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "remaining">The remaining fragment units.</param>
    private static void WriteLineBreak(StringBuilder output, ref int remaining)
    {
        if (remaining < ParagraphBreakLength)
        {
            return;
        }

        _ = output.Append(@"\line ");
        remaining -= ParagraphBreakLength;
    }

    /// <summary>Writes an encoded image and its display dimensions.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "bitmap">The bitmap value.</param>
    /// <param name = "image">The image value.</param>
    private static void WritePicture(StringBuilder output, BitmapSource bitmap, Image image)
    {
        var bytes = bitmap.GetEncodedBytes();
        var format = PictureFormat(bytes);
        if (format is null)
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
