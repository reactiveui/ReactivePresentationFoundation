// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Converts uncompressed, subsampled TIFF YCbCr data units to BGRA.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The YCbCr coefficients tag.</summary>
    private const ushort YCbCrCoefficientsTag = 529;

    /// <summary>The YCbCr subsampling tag.</summary>
    private const ushort YCbCrSubsamplingTag = 530;

    /// <summary>The reference black and white tag.</summary>
    private const ushort ReferenceBlackWhiteTag = 532;

    /// <summary>The default subsampling of TIFF YCbCr data.</summary>
    private const int DefaultSubsampling = 2;

    /// <summary>The largest subsampling factor.</summary>
    private const int LargestSubsampling = 4;

    /// <summary>The number of reference black and white values.</summary>
    private const int ReferenceValues = 6;

    /// <summary>The number of coefficient values.</summary>
    private const int CoefficientValues = 3;

    /// <summary>The number of conversion values: three coefficients and six reference values.</summary>
    private const int ConversionValues = CoefficientValues + ReferenceValues;

    /// <summary>The index of the first reference value in the conversion array.</summary>
    private const int ReferenceStart = 3;

    /// <summary>The index of the blue-difference reference black in the conversion array.</summary>
    private const int BlueReference = ReferenceStart + 2;

    /// <summary>The index of the red-difference reference black in the conversion array.</summary>
    private const int RedReference = ReferenceStart + 4;

    /// <summary>The index of the green luma coefficient in the conversion array.</summary>
    private const int GreenCoefficient = 1;

    /// <summary>The index of the blue luma coefficient in the conversion array.</summary>
    private const int BlueCoefficient = 2;

    /// <summary>The number of colour-difference samples in a data unit.</summary>
    private const int ChromaSamples = 2;

    /// <summary>The number of subsampling values.</summary>
    private const int SubsamplingValues = 2;

    /// <summary>Reads the subsampling, the luma coefficients and the reference black and white of a YCbCr frame.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    private static void ReadYCbCr(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        ReadSubsampling(data, directory, layout);
        ReadConversion(data, directory, layout.BigEndian, layout.YCbCrConversion);
    }

    /// <summary>Reads and checks the chroma subsampling factors.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    private static void ReadSubsampling(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        layout.SubsampleX = DefaultSubsampling;
        layout.SubsampleY = DefaultSubsampling;
        if (directory.TryGetValue(YCbCrSubsamplingTag, out var entry))
        {
            uint[] factors = Values(data, entry, layout.BigEndian);
            if (factors.Length != SubsamplingValues)
            {
                throw new FormatException(InvalidData);
            }

            layout.SubsampleX = (int)Math.Min(factors[0], int.MaxValue);
            layout.SubsampleY = (int)Math.Min(factors[1], int.MaxValue);
        }

        if (layout.SubsampleX is not (1 or DefaultSubsampling or LargestSubsampling) ||
            layout.SubsampleY is not (1 or DefaultSubsampling or LargestSubsampling) || layout.SubsampleY > layout.SubsampleX)
        {
            throw new NotSupportedException(UnsupportedData);
        }
    }

    /// <summary>Reads the luma coefficients and reference black and white values.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="conversion">Receives the three coefficients followed by the six reference values.</param>
    private static void ReadConversion(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, Span<double> conversion)
    {
        const double LumaRed = 0.299;
        const double LumaGreen = 0.587;
        const double LumaBlue = 0.114;
        const double Middle = 128;
        ReadOnlySpan<double> defaults = [LumaRed, LumaGreen, LumaBlue, 0, byte.MaxValue, Middle, byte.MaxValue, Middle, byte.MaxValue];
        defaults.CopyTo(conversion);
        ReadRationals(data, directory, YCbCrCoefficientsTag, bigEndian, conversion[..CoefficientValues]);
        ReadRationals(data, directory, ReferenceBlackWhiteTag, bigEndian, conversion.Slice(ReferenceStart, ReferenceValues));
        if (IsZero(conversion[GreenCoefficient]) || IsZero(conversion[ReferenceStart + 1] - conversion[ReferenceStart]) ||
            IsZero(conversion[BlueReference + 1] - conversion[BlueReference]) || IsZero(conversion[RedReference + 1] - conversion[RedReference]))
        {
            throw new FormatException(InvalidData);
        }
    }

    /// <summary>Reads an optional field of unsigned rationals into the given values, which keep their defaults when the field is absent.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="tag">The field tag.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="values">The values.</param>
    private static void ReadRationals(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, ushort tag, bool bigEndian, Span<double> values)
    {
        if (!directory.TryGetValue(tag, out var entry))
        {
            return;
        }

        if (entry.Type != RationalType || entry.Count != values.Length)
        {
            throw new FormatException(InvalidData);
        }

        int start = CheckedOffset(data, ReadUInt32(data, entry.ValueOffset, bigEndian), (uint)(values.Length * HeaderSize));
        for (int index = 0; index < values.Length; index++)
        {
            uint numerator = ReadUInt32(data, start + (index * HeaderSize), bigEndian);
            uint denominator = ReadUInt32(data, start + (index * HeaderSize) + LongSize, bigEndian);
            values[index] = denominator == 0 ? throw new FormatException(InvalidData) : (double)numerator / denominator;
        }
    }

    /// <summary>Converts the data units of one segment to BGRA.</summary>
    /// <param name="decoded">The data units: the luma samples of a unit row by row, then blue and red difference.</param>
    /// <param name="pixels">The output pixels.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="x">The first column of the segment.</param>
    /// <param name="y">The first row of the segment.</param>
    /// <param name="rows">The rows of the segment.</param>
    private static void EmitYCbCr(ReadOnlySpan<byte> decoded, byte[] pixels, TiffLayout layout, int x, int y, int rows)
    {
        int unitWidth = layout.SubsampleX;
        int unitHeight = layout.SubsampleY;
        int lumaCount = unitWidth * unitHeight;
        int unitSize = lumaCount + ChromaSamples;
        int across = (layout.SegmentWidth + unitWidth - 1) / unitWidth;
        int down = (rows + unitHeight - 1) / unitHeight;
        double[] conversion = layout.YCbCrConversion;
        for (int unitRow = 0; unitRow < down; unitRow++)
        {
            for (int unitColumn = 0; unitColumn < across; unitColumn++)
            {
                ReadOnlySpan<byte> unit = decoded.Slice(((unitRow * across) + unitColumn) * unitSize, unitSize);
                double blue = Scale(unit[lumaCount], conversion, BlueReference, sbyte.MaxValue);
                double red = Scale(unit[lumaCount + 1], conversion, RedReference, sbyte.MaxValue);
                for (int sample = 0; sample < lumaCount; sample++)
                {
                    int column = (unitColumn * unitWidth) + (sample % unitWidth);
                    int row = (unitRow * unitHeight) + (sample / unitWidth);
                    if (column >= layout.SegmentWidth || row >= rows || x + column >= layout.Width || y + row >= layout.Height)
                    {
                        continue;
                    }

                    double luma = Scale(unit[sample], conversion, ReferenceStart, byte.MaxValue);
                    WriteRgb(pixels.AsSpan(((y + row) * layout.Stride) + ((x + column) * BytesPerPixel), BytesPerPixel), luma, blue, red, conversion);
                }
            }
        }
    }

    /// <summary>Scales a code to its component value through the reference black and white.</summary>
    /// <param name="code">The stored code.</param>
    /// <param name="conversion">The conversion values.</param>
    /// <param name="reference">The index of the reference black of the component.</param>
    /// <param name="range">The coding range: 255 for luma, 127 for the colour differences.</param>
    /// <returns>The component value.</returns>
    private static double Scale(byte code, double[] conversion, int reference, double range) =>
        (code - conversion[reference]) * range / (conversion[reference + 1] - conversion[reference]);

    /// <summary>Writes one opaque BGRA pixel from luma and colour differences.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <param name="luma">The luma.</param>
    /// <param name="blue">The blue difference.</param>
    /// <param name="red">The red difference.</param>
    /// <param name="conversion">The luma coefficients.</param>
    private static void WriteRgb(Span<byte> pixel, double luma, double blue, double red, double[] conversion)
    {
        const double Two = 2;
        double r = luma + (red * (Two - (Two * conversion[0])));
        double b = luma + (blue * (Two - (Two * conversion[BlueCoefficient])));
        double g = (luma - (conversion[BlueCoefficient] * b) - (conversion[0] * r)) / conversion[GreenCoefficient];
        pixel[0] = ToByte(b);
        pixel[1] = ToByte(g);
        pixel[RedOffset] = ToByte(r);
        pixel[AlphaOffset] = byte.MaxValue;
    }

    /// <summary>Checks whether a divisor is zero.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is zero.</returns>
    private static bool IsZero(double value) => Math.Abs(value) < double.Epsilon;

    /// <summary>Rounds and clamps a channel.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The channel.</returns>
    private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, byte.MaxValue);
}
