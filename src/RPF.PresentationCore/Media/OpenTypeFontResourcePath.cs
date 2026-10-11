// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Globalization;
using System.Text;

namespace System.Windows.Media;

/// <summary>Checks the supported subset of escaped application font-resource paths.</summary>
internal static class OpenTypeFontResourcePath
{
    /// <summary>Checks whether a path contains an escape outside the supported name-character and UTF-8 subset.</summary>
    /// <param name="path">The escaped path.</param>
    /// <param name="allowSemicolon">Whether image and profile names may contain encoded semicolons.</param>
    /// <returns>Whether the path contains an unsupported escape.</returns>
    internal static bool HasUnsupportedEscape(string path, bool allowSemicolon = false)
    {
        const int maximumUtf8Bytes = 4;
        const int escapedByteLength = 3;
        Span<byte> bytes = stackalloc byte[maximumUtf8Bytes];
        for (var index = 0; index < path.Length; index++)
        {
            if (path[index] != '%')
            {
                continue;
            }

            if (!TryReadEscapedByte(path, index, out var first))
            {
                return true;
            }

            var count = GetEncodedCharacterLength(first, allowSemicolon);
            if (count == 0 || !TryReadEscapedCharacter(path, index, bytes, count))
            {
                return true;
            }

            index += (count * escapedByteLength) - 1;
        }

        return false;
    }

    /// <summary>Reads one percent-encoded byte.</summary>
    /// <param name="path">The escaped path.</param>
    /// <param name="index">The position of the escape marker.</param>
    /// <param name="value">The decoded byte.</param>
    /// <returns>Whether the escape contains a hexadecimal byte.</returns>
    private static bool TryReadEscapedByte(string path, int index, out byte value)
    {
        const int hexDigits = 2;
        const int escapedByteLength = 3;
        value = 0;
        return index >= 0 && index <= path.Length - escapedByteLength && path[index] == '%'
            && byte.TryParse(path.AsSpan(index + 1, hexDigits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Gets the length of an allowed encoded character.</summary>
    /// <param name="first">The first encoded byte.</param>
    /// <param name="allowSemicolon">Whether an encoded semicolon is supported.</param>
    /// <returns>The number of bytes, or zero when the character is unsupported.</returns>
    private static int GetEncodedCharacterLength(byte first, bool allowSemicolon)
    {
        const byte encodedSpace = 0x20;
        const byte encodedNumberSign = 0x23;
        const byte encodedPercent = 0x25;
        const byte encodedQuestionMark = 0x3f;
        const byte encodedSemicolon = 0x3b;
        const byte firstTwoByte = 0xc2;
        const byte lastTwoByte = 0xdf;
        const byte firstThreeByte = 0xe0;
        const byte lastThreeByte = 0xef;
        const byte firstFourByte = 0xf0;
        const byte lastFourByte = 0xf4;
        const int twoBytes = 2;
        const int threeBytes = 3;
        const int fourBytes = 4;
        return first switch
        {
            encodedSpace or encodedNumberSign or encodedPercent or encodedQuestionMark => 1,
            encodedSemicolon when allowSemicolon => 1,
            >= firstTwoByte and <= lastTwoByte => twoBytes,
            >= firstThreeByte and <= lastThreeByte => threeBytes,
            >= firstFourByte and <= lastFourByte => fourBytes,
            _ => 0,
        };
    }

    /// <summary>Checks a complete percent-encoded UTF-8 character.</summary>
    /// <param name="path">The escaped path.</param>
    /// <param name="index">The position of the first escape marker.</param>
    /// <param name="bytes">The scratch byte buffer.</param>
    /// <param name="count">The expected byte count.</param>
    /// <returns>Whether the sequence is a valid allowed character.</returns>
    private static bool TryReadEscapedCharacter(string path, int index, Span<byte> bytes, int count)
    {
        const int escapedByteLength = 3;
        if (index > path.Length - (count * escapedByteLength))
        {
            return false;
        }

        for (var offset = 0; offset < count; offset++)
        {
            if (!TryReadEscapedByte(path, index + (offset * escapedByteLength), out bytes[offset]))
            {
                return false;
            }
        }

        return Rune.DecodeFromUtf8(bytes[..count], out _, out var consumed) == OperationStatus.Done && consumed == count;
    }
}
