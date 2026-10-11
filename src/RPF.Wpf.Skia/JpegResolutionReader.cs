// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.Wpf.Skia;

/// <summary>Reads JPEG JFIF and EXIF density metadata in the order observed in WPF.</summary>
internal static class JpegResolutionReader
{
    /// <summary>The first JPEG application marker.</summary>
    private const byte App0 = 0xE0;

    /// <summary>The EXIF application marker.</summary>
    private const byte App1 = 0xE1;

    /// <summary>The JPEG start-of-scan marker.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The JPEG end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The marker prefix byte.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>Reads the density information from JPEG headers before the first scan.</summary>
    /// <param name="bytes">The encoded JPEG.</param>
    /// <returns>The horizontal and vertical DPI.</returns>
    internal static (double X, double Y) Read(ReadOnlySpan<byte> bytes)
    {
        const int StartOffset = 2;
        const int LengthBytes = 2;
        var state = new DensityState();
        int offset = StartOffset;
        while (TryReadMarker(bytes, ref offset, out byte marker))
        {
            if (marker is StartOfScan or EndOfImage)
            {
                break;
            }

            if (IsStandalone(marker))
            {
                continue;
            }

            if (offset > bytes.Length - LengthBytes)
            {
                break;
            }

            int size = BinaryPrimitives.ReadUInt16BigEndian(bytes[offset..]);
            if (size < LengthBytes || size > bytes.Length - offset)
            {
                break;
            }

            var payload = bytes.Slice(offset + LengthBytes, size - LengthBytes);
            ReadSegment(marker, payload, state);
            offset += size;
        }

        return state.GetDpi();
    }

    /// <summary>Finds the next JPEG marker, allowing fill bytes and intervening data.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="offset">The current input offset.</param>
    /// <param name="marker">The marker value.</param>
    /// <returns>Whether a marker was found.</returns>
    private static bool TryReadMarker(ReadOnlySpan<byte> bytes, ref int offset, out byte marker)
    {
        while (offset < bytes.Length && bytes[offset] != MarkerPrefix)
        {
            offset++;
        }

        while (offset < bytes.Length && bytes[offset] == MarkerPrefix)
        {
            offset++;
        }

        if (offset >= bytes.Length)
        {
            marker = 0;
            return false;
        }

        marker = bytes[offset];
        offset++;
        return true;
    }

    /// <summary>Identifies markers without a length field.</summary>
    /// <param name="marker">The marker value.</param>
    /// <returns>Whether it is a standalone marker.</returns>
    private static bool IsStandalone(byte marker) => marker is 0 or 1 or >= 0xD0 and <= 0xD8;

    /// <summary>Applies a recognized metadata segment.</summary>
    /// <param name="marker">The marker value.</param>
    /// <param name="payload">The marker payload.</param>
    /// <param name="state">The accumulated density state.</param>
    private static void ReadSegment(byte marker, ReadOnlySpan<byte> payload, DensityState state)
    {
        if (marker == App0)
        {
            ReadJfif(payload, state);
        }
        else if (marker == App1 && !payload.IsEmpty)
        {
            bool useValues = !state.SeenApp1;
            state.SeenApp1 = true;
            if (payload.StartsWith("Exif\0\0"u8))
            {
                const int ExifSignatureLength = 6;
                ExifResolutionReader.Read(payload[ExifSignatureLength..], state, useValues);
            }
        }
    }

    /// <summary>Reads the fixed JFIF density fields.</summary>
    /// <param name="payload">The APP0 payload.</param>
    /// <param name="state">The accumulated state.</param>
    private static void ReadJfif(ReadOnlySpan<byte> payload, DensityState state)
    {
        const int RequiredBytes = 14;
        const int UnitOffset = 7;
        const int XOffset = 8;
        const int YOffset = 10;
        const int ThumbnailWidthOffset = 12;
        const int ThumbnailHeightOffset = 13;
        const int ThumbnailChannels = 3;
        const byte InchUnit = 1;
        const byte CentimeterUnit = 2;
        if (!payload.StartsWith("JFIF\0"u8))
        {
            return;
        }

        if (payload.Length < RequiredBytes || payload.Length - RequiredBytes < payload[ThumbnailWidthOffset] * payload[ThumbnailHeightOffset] * ThumbnailChannels)
        {
            throw new IOException("The JFIF metadata is incomplete.");
        }

        state.X = BinaryPrimitives.ReadUInt16BigEndian(payload[XOffset..]);
        state.Y = BinaryPrimitives.ReadUInt16BigEndian(payload[YOffset..]);
        state.Unit = payload[UnitOffset] switch { InchUnit => JpegDensityUnit.Inch, CentimeterUnit => JpegDensityUnit.Centimeter, _ => JpegDensityUnit.Unspecified };
    }

    /// <summary>Holds the latest applicable density fields.</summary>
    internal sealed class DensityState
    {
        /// <summary>The default resolution in dots per inch.</summary>
        private const double DefaultDpi = 96;

        /// <summary>The conversion from dots per centimeter to dots per inch.</summary>
        private const double CentimetersPerInch = 2.54;

        /// <summary>Gets or sets the horizontal density.</summary>
        internal ushort X { get; set; } = 1;

        /// <summary>Gets or sets the vertical density.</summary>
        internal ushort Y { get; set; } = 1;

        /// <summary>Gets or sets the density unit.</summary>
        internal JpegDensityUnit Unit { get; set; }

        /// <summary>Gets or sets whether a nonempty APP1 has been encountered.</summary>
        internal bool SeenApp1 { get; set; }

        /// <summary>Converts the accumulated density to WPF DPI values.</summary>
        /// <returns>The horizontal and vertical DPI.</returns>
        internal (double X, double Y) GetDpi() => Unit switch
        {
            JpegDensityUnit.Inch => (X, Y),
            JpegDensityUnit.Centimeter => ((float)(X * CentimetersPerInch), (float)(Y * CentimetersPerInch)),
            _ => (DefaultDpi, DefaultDpi),
        };
    }
}
