// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Media;

/// <summary>Maps the Macintosh script encodings and the legacy Windows code pages of cmap and name records to .NET code pages.</summary>
internal static class OpenTypeLegacyEncodings
{
    /// <summary>The Macintosh platform identifier.</summary>
    internal const int MacintoshPlatform = 1;

    /// <summary>The Windows platform identifier.</summary>
    internal const int WindowsPlatform = 3;

    /// <summary>The Macintosh Roman encoding identifier.</summary>
    internal const int MacintoshRomanEncoding = 0;

    /// <summary>The Macintosh Japanese encoding identifier.</summary>
    private const int MacintoshJapaneseEncoding = 1;

    /// <summary>The Macintosh Traditional Chinese encoding identifier.</summary>
    private const int MacintoshTraditionalChineseEncoding = 2;

    /// <summary>The Macintosh Korean encoding identifier.</summary>
    private const int MacintoshKoreanEncoding = 3;

    /// <summary>The Macintosh Arabic encoding identifier.</summary>
    private const int MacintoshArabicEncoding = 4;

    /// <summary>The Macintosh Hebrew encoding identifier.</summary>
    private const int MacintoshHebrewEncoding = 5;

    /// <summary>The Macintosh Greek encoding identifier.</summary>
    private const int MacintoshGreekEncoding = 6;

    /// <summary>The Macintosh Russian (Cyrillic) encoding identifier.</summary>
    private const int MacintoshCyrillicEncoding = 7;

    /// <summary>The Macintosh Thai encoding identifier.</summary>
    private const int MacintoshThaiEncoding = 21;

    /// <summary>The Macintosh Simplified Chinese encoding identifier.</summary>
    private const int MacintoshSimplifiedChineseEncoding = 25;

    /// <summary>The Macintosh Slavic (Central European) encoding identifier.</summary>
    private const int MacintoshSlavicEncoding = 29;

    /// <summary>The Windows Shift-JIS encoding identifier.</summary>
    private const int WindowsShiftJisEncoding = 2;

    /// <summary>The Windows PRC (GBK) encoding identifier.</summary>
    private const int WindowsPrcEncoding = 3;

    /// <summary>The Windows Big5 encoding identifier.</summary>
    private const int WindowsBig5Encoding = 4;

    /// <summary>The Windows Wansung (Korean) encoding identifier.</summary>
    private const int WindowsWansungEncoding = 5;

    /// <summary>The Windows Johab encoding identifier.</summary>
    private const int WindowsJohabEncoding = 6;

    /// <summary>The code page of Macintosh Roman.</summary>
    private const int MacintoshRomanCodePage = 10_000;

    /// <summary>The code page of Macintosh Japanese.</summary>
    private const int MacintoshJapaneseCodePage = 10_001;

    /// <summary>The code page of Macintosh Traditional Chinese.</summary>
    private const int MacintoshTraditionalChineseCodePage = 10_002;

    /// <summary>The code page of Macintosh Korean.</summary>
    private const int MacintoshKoreanCodePage = 10_003;

    /// <summary>The code page of Macintosh Arabic.</summary>
    private const int MacintoshArabicCodePage = 10_004;

    /// <summary>The code page of Macintosh Hebrew.</summary>
    private const int MacintoshHebrewCodePage = 10_005;

    /// <summary>The code page of Macintosh Greek.</summary>
    private const int MacintoshGreekCodePage = 10_006;

    /// <summary>The code page of Macintosh Cyrillic.</summary>
    private const int MacintoshCyrillicCodePage = 10_007;

    /// <summary>The code page of Macintosh Simplified Chinese.</summary>
    private const int MacintoshSimplifiedChineseCodePage = 10_008;

    /// <summary>The code page of Macintosh Thai.</summary>
    private const int MacintoshThaiCodePage = 10_021;

    /// <summary>The code page of Macintosh Central European.</summary>
    private const int MacintoshSlavicCodePage = 10_029;

    /// <summary>The code page of Shift-JIS.</summary>
    private const int ShiftJisCodePage = 932;

    /// <summary>The code page of GBK.</summary>
    private const int GbkCodePage = 936;

    /// <summary>The code page of Wansung.</summary>
    private const int WansungCodePage = 949;

    /// <summary>The code page of Big5.</summary>
    private const int Big5CodePage = 950;

    /// <summary>The code page of Johab.</summary>
    private const int JohabCodePage = 1361;

    /// <summary>The largest code with a single byte.</summary>
    private const int LastSingleByteCode = 0xFF;

    /// <summary>The character a decoder substitutes for a byte sequence the code page does not define; it is not a character of any code page.</summary>
    private const string Undefined = "￿";

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of bytes of a double-byte code.</summary>
    private const int DoubleByteLength = 2;

    /// <summary>Gets the code page of the character codes of an encoding record.</summary>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding identifier.</param>
    /// <returns>The .NET code page, or zero when the encoding is not a supported legacy encoding.</returns>
    internal static int GetCodePage(int platform, int encoding) => platform switch
    {
        MacintoshPlatform => GetMacintoshCodePage(encoding),
        WindowsPlatform => encoding switch
        {
            WindowsShiftJisEncoding => ShiftJisCodePage,
            WindowsPrcEncoding => GbkCodePage,
            WindowsBig5Encoding => Big5CodePage,
            WindowsWansungEncoding => WansungCodePage,
            WindowsJohabEncoding => JohabCodePage,
            _ => 0,
        },
        _ => 0,
    };

    /// <summary>Gets the encoding of the text of a Macintosh name record.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <returns>The encoding, or null when the script is not supported or the host has no table for it.</returns>
    internal static Encoding? GetMacintoshNameEncoding(int encoding)
    {
        var codePage = GetMacintoshCodePage(encoding);
        return codePage == 0 ? null : CodePagesEncodingProvider.Instance.GetEncoding(codePage);
    }

    /// <summary>Gets a decoder that turns an undefined byte sequence into a marker character instead of a replacement.</summary>
    /// <param name="codePage">The .NET code page.</param>
    /// <returns>The encoding, or null when the host has no table for the code page.</returns>
    internal static Encoding? GetCodeDecoder(int codePage) =>
        CodePagesEncodingProvider.Instance.GetEncoding(codePage, EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(Undefined));

    /// <summary>Converts a character code of a legacy character map to a Unicode code unit.</summary>
    /// <param name="decoder">The decoder from <see cref="GetCodeDecoder"/>.</param>
    /// <param name="code">The character code: one byte, or two bytes with the lead byte first.</param>
    /// <param name="character">The Unicode code unit.</param>
    /// <returns>Whether the code is defined by the code page and stands for one BMP character.</returns>
    internal static bool TryDecode(Encoding decoder, int code, out char character)
    {
        Span<byte> bytes = stackalloc byte[DoubleByteLength];
        Span<char> chars = stackalloc char[DoubleByteLength + 1];
        var length = 1;
        bytes[0] = (byte)code;
        if (code > LastSingleByteCode)
        {
            bytes[0] = (byte)(code >> ByteBits);
            bytes[1] = (byte)code;
            length = DoubleByteLength;
        }

        var count = decoder.GetChars(bytes[..length], chars);
        character = chars[0];
        return count == 1 && character != Undefined[0] && !char.IsSurrogate(character);
    }

    /// <summary>Gets the code page of a Macintosh script.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <returns>The .NET code page, or zero.</returns>
    private static int GetMacintoshCodePage(int encoding) => encoding switch
    {
        MacintoshRomanEncoding => MacintoshRomanCodePage,
        MacintoshJapaneseEncoding => MacintoshJapaneseCodePage,
        MacintoshTraditionalChineseEncoding => MacintoshTraditionalChineseCodePage,
        MacintoshKoreanEncoding => MacintoshKoreanCodePage,
        MacintoshArabicEncoding => MacintoshArabicCodePage,
        MacintoshHebrewEncoding => MacintoshHebrewCodePage,
        MacintoshGreekEncoding => MacintoshGreekCodePage,
        MacintoshCyrillicEncoding => MacintoshCyrillicCodePage,
        MacintoshThaiEncoding => MacintoshThaiCodePage,
        MacintoshSimplifiedChineseEncoding => MacintoshSimplifiedChineseCodePage,
        MacintoshSlavicEncoding => MacintoshSlavicCodePage,
        _ => 0,
    };
}
