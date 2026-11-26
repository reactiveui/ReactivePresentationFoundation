// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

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
}
