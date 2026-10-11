// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Imaging;

/// <summary>Maps the failures of image decoding to the exceptions that WPF throws for the Windows Imaging Component error codes.</summary>
/// <remarks>
/// The message texts are those of the WPF resources <c>Image_ComponentNotFound</c>, <c>Image_DecoderError</c>, <c>Image_UnknownFormat</c>, <c>Image_FrameMissing</c>,
/// <c>Image_BadMetadataHeader</c> and <c>Image_BadStreamData</c>. The mapping of the codes follows <c>HRESULT.Check</c>; the source of that method is not part of the
/// WPF sources that this code was ported from, so the table is the documented meaning of each <c>WINCODEC_ERR_*</c> code.
/// </remarks>
internal static class ImagingFailures
{
    /// <summary>The message of <c>WINCODEC_ERR_COMPONENTNOTFOUND</c>: no codec knows the data.</summary>
    internal const string ComponentNotFoundMessage = "No imaging component suitable to complete this operation was found.";

    /// <summary>The message of a codec that failed on data of its own format.</summary>
    internal const string DecoderErrorMessage = "The image decoder cannot decode the image. The image might be corrupted.";

    /// <summary>The message of <c>WINCODEC_ERR_UNKNOWNIMAGEFORMAT</c>.</summary>
    internal const string UnknownFormatMessage = "The image format is unrecognized.";

    /// <summary>The message of <c>WINCODEC_ERR_FRAMEMISSING</c>.</summary>
    internal const string FrameMissingMessage = "The image is missing a frame.";

    /// <summary>The message of <c>WINCODEC_ERR_BADMETADATAHEADER</c>.</summary>
    internal const string BadMetadataHeaderMessage = "The metadata header is invalid.";

    /// <summary>The message of <c>WINCODEC_ERR_BADSTREAMDATA</c>.</summary>
    internal const string BadStreamDataMessage = "The stream is corrupted.";

    /// <summary>The <c>WINCODEC_ERR_WRONGSTATE</c> code.</summary>
    internal const int WrongState = unchecked((int)0x88982F04);

    /// <summary>The <c>WINCODEC_ERR_VALUEOUTOFRANGE</c> code.</summary>
    internal const int ValueOutOfRange = unchecked((int)0x88982F05);

    /// <summary>The <c>WINCODEC_ERR_UNKNOWNIMAGEFORMAT</c> code.</summary>
    internal const int UnknownImageFormat = unchecked((int)0x88982F07);

    /// <summary>The <c>WINCODEC_ERR_UNSUPPORTEDVERSION</c> code.</summary>
    internal const int UnsupportedVersion = unchecked((int)0x88982F0B);

    /// <summary>The <c>WINCODEC_ERR_NOTINITIALIZED</c> code.</summary>
    internal const int NotInitialized = unchecked((int)0x88982F0C);

    /// <summary>The <c>WINCODEC_ERR_ALREADYLOCKED</c> code.</summary>
    internal const int AlreadyLocked = unchecked((int)0x88982F0D);

    /// <summary>The <c>WINCODEC_ERR_PALETTEUNAVAILABLE</c> code.</summary>
    internal const int PaletteUnavailable = unchecked((int)0x88982F45);

    /// <summary>The <c>WINCODEC_ERR_COMPONENTNOTFOUND</c> code.</summary>
    internal const int ComponentNotFound = unchecked((int)0x88982F50);

    /// <summary>The <c>WINCODEC_ERR_IMAGESIZEOUTOFRANGE</c> code.</summary>
    internal const int ImageSizeOutOfRange = unchecked((int)0x88982F51);

    /// <summary>The <c>WINCODEC_ERR_BADIMAGE</c> code.</summary>
    internal const int BadImage = unchecked((int)0x88982F60);

    /// <summary>The <c>WINCODEC_ERR_BADHEADER</c> code.</summary>
    internal const int BadHeader = unchecked((int)0x88982F61);

    /// <summary>The <c>WINCODEC_ERR_FRAMEMISSING</c> code.</summary>
    internal const int FrameMissing = unchecked((int)0x88982F62);

    /// <summary>The <c>WINCODEC_ERR_BADMETADATAHEADER</c> code.</summary>
    internal const int BadMetadataHeader = unchecked((int)0x88982F63);

    /// <summary>The <c>WINCODEC_ERR_BADSTREAMDATA</c> code.</summary>
    internal const int BadStreamData = unchecked((int)0x88982F70);

    /// <summary>The <c>WINCODEC_ERR_STREAMWRITE</c> code.</summary>
    internal const int StreamWrite = unchecked((int)0x88982F71);

    /// <summary>The <c>WINCODEC_ERR_STREAMREAD</c> code.</summary>
    internal const int StreamRead = unchecked((int)0x88982F72);

    /// <summary>The <c>WINCODEC_ERR_STREAMNOTAVAILABLE</c> code.</summary>
    internal const int StreamNotAvailable = unchecked((int)0x88982F73);

    /// <summary>The <c>WINCODEC_ERR_UNSUPPORTEDPIXELFORMAT</c> code.</summary>
    internal const int UnsupportedPixelFormat = unchecked((int)0x88982F80);

    /// <summary>The <c>WINCODEC_ERR_UNSUPPORTEDOPERATION</c> code.</summary>
    internal const int UnsupportedOperation = unchecked((int)0x88982F81);

    /// <summary>The <c>WINCODEC_ERR_INSUFFICIENTBUFFER</c> code.</summary>
    internal const int InsufficientBuffer = unchecked((int)0x88982F8C);

    /// <summary>The <c>E_INVALIDARG</c> code.</summary>
    internal const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The lowest code of the Windows Imaging Component.</summary>
    private const uint FirstWicCode = 0x88982F00;

    /// <summary>The highest code of the Windows Imaging Component.</summary>
    private const uint LastWicCode = 0x88982FFF;

    /// <summary>Creates the exception that <c>HRESULT.Check</c> throws for a failed code.</summary>
    /// <param name="hr">The failed HRESULT.</param>
    /// <param name="inner">The failure that carried the code, or null.</param>
    /// <returns>The exception.</returns>
    internal static Exception FromHResult(int hr, Exception? inner = null) =>
        FileFormatMessage(hr) is { } message ? new FileFormatException(message, inner) : FromOtherCode(hr, inner);

    /// <summary>Tells whether an HRESULT is a failure code of the Windows Imaging Component.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <returns>Whether the code is in the range of the <c>WINCODEC_ERR_*</c> codes.</returns>
    internal static bool IsWicCode(int hr) => (uint)hr is >= FirstWicCode and <= LastWicCode;

    /// <summary>Gets the exception that WPF throws when no codec recognizes the data, which is the case for empty data too.</summary>
    /// <returns>The exception.</returns>
    internal static NotSupportedException NoComponent() => new(ComponentNotFoundMessage);

    /// <summary>Tells whether a failure of the host decoder is one that <see cref="FromDecodeFailure"/> may replace.</summary>
    /// <param name="failure">The failure of the host.</param>
    /// <returns>Whether the failure is damaged data, an unsupported format or a COM failure.</returns>
    internal static bool IsMappable(Exception failure) => IsDamage(failure) || failure is NotSupportedException or ExternalException;

    /// <summary>Converts a failure of the host decoder to the exception that WPF throws for the same data.</summary>
    /// <param name="failure">The failure of the host.</param>
    /// <param name="format">The container the data was recognized as.</param>
    /// <returns>The exception to throw, which is <paramref name="failure"/> when it is already one of WPF's exceptions or has no counterpart.</returns>
    /// <remarks>
    /// Data of a container that none of the built-in codecs recognizes gives the exception of <c>WINCODEC_ERR_COMPONENTNOTFOUND</c>: a host that
    /// reads more formats than WIC does shows its failures for them in the same way. Damaged data of a recognized container gives a <see cref="FileFormatException"/>.
    /// </remarks>
    internal static Exception FromDecodeFailure(Exception failure, BitmapContainerFormat format)
    {
        if (failure is FileFormatException)
        {
            return failure;
        }

        if (IsWicCode(failure.HResult))
        {
            return FromHResult(failure.HResult, failure);
        }

        if (format == BitmapContainerFormat.Unknown)
        {
            return IsDamage(failure) || failure is NotSupportedException ? new NotSupportedException(ComponentNotFoundMessage, failure) : failure;
        }

        return IsDamage(failure) ? new FileFormatException(DecoderErrorMessage, failure) : failure;
    }

    /// <summary>Gets the message of the <see cref="FileFormatException"/> for a code that says the data is damaged.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <returns>The message, or null when the code is not about damaged data.</returns>
    private static string? FileFormatMessage(int hr) => hr switch
    {
        UnknownImageFormat => UnknownFormatMessage,
        FrameMissing => FrameMissingMessage,
        BadMetadataHeader => BadMetadataHeaderMessage,
        BadStreamData => BadStreamDataMessage,
        BadImage or BadHeader or StreamRead or StreamWrite => DecoderErrorMessage,
        _ => null,
    };

    /// <summary>Creates the exception for a code that does not say the data is damaged.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <param name="inner">The failure that carried the code, or null.</param>
    /// <returns>The exception.</returns>
    private static Exception FromOtherCode(int hr, Exception? inner) => hr switch
    {
        ComponentNotFound => new NotSupportedException(ComponentNotFoundMessage, inner),
        StreamNotAvailable => new IOException(inner?.Message, inner),
        _ => FromStateOrRange(hr, inner),
    };

    /// <summary>Creates the exception for the codes about unsupported features, the state of the component and values out of range.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <param name="inner">The failure that carried the code, or null.</param>
    /// <returns>The exception.</returns>
    private static Exception FromStateOrRange(int hr, Exception? inner)
    {
        if (IsUnsupported(hr))
        {
            return new NotSupportedException(inner?.Message, inner);
        }

        if (IsWrongState(hr))
        {
            return new InvalidOperationException(inner?.Message, inner);
        }

        return IsOutOfRange(hr) ? new ArgumentException(inner?.Message, inner) : Marshal.GetExceptionForHR(hr) ?? new InvalidOperationException(inner?.Message, inner);
    }

    /// <summary>Tells whether a code says that the component does not support the feature.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <returns>Whether the code is one of the unsupported codes.</returns>
    private static bool IsUnsupported(int hr) => hr is UnsupportedPixelFormat or UnsupportedOperation or UnsupportedVersion or PaletteUnavailable;

    /// <summary>Tells whether a code says that the component is in the wrong state.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <returns>Whether the code is one of the state codes.</returns>
    private static bool IsWrongState(int hr) => hr is WrongState or NotInitialized or AlreadyLocked;

    /// <summary>Tells whether a code says that an argument or a size is out of range.</summary>
    /// <param name="hr">The HRESULT.</param>
    /// <returns>Whether the code is one of the range codes.</returns>
    private static bool IsOutOfRange(int hr) => hr is ValueOutOfRange or ImageSizeOutOfRange or InsufficientBuffer or InvalidArgument;

    /// <summary>Tells whether a failure says that the data is damaged or malformed.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>Whether the failure is a format, data, end of stream or argument failure.</returns>
    private static bool IsDamage(Exception failure) => failure is FormatException or InvalidDataException or EndOfStreamException or ArgumentException;
}
