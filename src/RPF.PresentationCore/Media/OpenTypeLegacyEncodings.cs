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
    /// <param name="language">The Macintosh language identifier of a platform 1 map, or <see cref="OpenTypeMacintoshEncodings.NoLanguage"/>.</param>
    /// <returns>The .NET code page, or zero when the encoding is not a supported legacy encoding.</returns>
    internal static int GetCodePage(int platform, int encoding, int language = OpenTypeMacintoshEncodings.NoLanguage) => platform switch
    {
        MacintoshPlatform => OpenTypeMacintoshEncodings.GetCodePage(encoding, language),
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

    /// <summary>Checks whether the character codes of a code page value of <see cref="GetCodePage"/> can be converted on this host.</summary>
    /// <param name="codePage">The value of <see cref="GetCodePage"/>.</param>
    /// <returns>Whether the value identifies a built-in table or a code page the host has.</returns>
    internal static bool IsSupported(int codePage) => codePage < 0 || GetCodeDecoder(codePage) is not null;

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
}
