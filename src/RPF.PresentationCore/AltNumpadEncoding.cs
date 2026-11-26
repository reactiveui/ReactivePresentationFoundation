// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
using System.Globalization;
using System.Text;

namespace System.Windows.Input;

/// <summary>Converts the number typed on the numeric keypad with Alt held to text, as the Windows keyboard driver does.</summary>
internal static class AltNumpadEncoding
{
    /// <summary>The largest number that is one byte of a code page.</summary>
    private const int SingleByteLimit = 0xFF;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The OEM code page of the United States, which is used when the culture does not name one.</summary>
    private const int FallbackOemCodePage = 437;

    /// <summary>Stores whether the code page encoding provider has been registered.</summary>
    private static bool _providerRegistered;

    /// <summary>Converts a number to the text of a code page.</summary>
    /// <param name="codePage">The code page.</param>
    /// <param name="code">The number: a byte, or a lead byte and a trail byte.</param>
    /// <returns>The text, which is the character of the number itself when the code page is not available.</returns>
    internal static string Decode(int codePage, int code)
    {
        Span<byte> buffer = stackalloc byte[2];
        var bytes = ToBytes(code, buffer);
        try
        {
            RegisterProvider();
            return Encoding.GetEncoding(codePage).GetString(bytes);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            return ((char)code).ToString();
        }
    }

    /// <summary>Gets the OEM code page of the current culture.</summary>
    /// <returns>The code page.</returns>
    internal static int OemCodePage()
    {
        var page = CultureInfo.CurrentCulture.TextInfo.OEMCodePage;
        return page > 1 ? page : FallbackOemCodePage;
    }

    /// <summary>Splits a number into the one or two bytes that the code page reads.</summary>
    /// <param name="code">The number.</param>
    /// <param name="destination">The two-byte buffer.</param>
    /// <returns>The used part of the buffer.</returns>
    private static ReadOnlySpan<byte> ToBytes(int code, Span<byte> destination)
    {
        if (code > SingleByteLimit)
        {
            destination[0] = (byte)(code >> ByteBits);
            destination[1] = (byte)code;
            return destination;
        }

        destination[0] = (byte)code;
        return destination[..1];
    }

    /// <summary>Makes the legacy code pages available, once.</summary>
    private static void RegisterProvider()
    {
        if (_providerRegistered)
        {
            return;
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _providerRegistered = true;
    }
}
