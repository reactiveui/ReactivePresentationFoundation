// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strenc.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers;
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts one macroblock row of source pixels into the internal channels of the JPEG XR encoder planes.</summary>
internal sealed class JpegXrEncoderInput : IDisposable
{
    /// <summary>The fractional bits of the 32-bit integer formats.</summary>
    internal const int IntegerShift = 10;

    /// <summary>The mantissa bits of the internal float samples.</summary>
    internal const int FloatMantissaBits = 13;

    /// <summary>The exponent bias of the internal float samples.</summary>
    internal const int FloatExponentBias = 4;

    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number 3.</summary>
    private const int Number3 = 3;

    /// <summary>The number 4.</summary>
    private const int Number4 = 4;

    /// <summary>The number 6.</summary>
    private const int Number6 = 6;

    /// <summary>The number 7.</summary>
    private const int Number7 = 7;

    /// <summary>The number 8.</summary>
    private const int Number8 = 8;

    /// <summary>The number 12.</summary>
    private const int Number12 = 12;

    /// <summary>The number 15.</summary>
    private const int Number15 = 15;

    /// <summary>The number of lines and columns of a macroblock.</summary>
    private const int MacroblockSize = 16;

    /// <summary>The number of samples of a macroblock.</summary>
    private const int MacroblockLength = MacroblockSize * MacroblockSize;

    /// <summary>The number of lines and columns of a 4:2:0 chroma macroblock.</summary>
    private const int ChromaSize = 8;

    /// <summary>The number of samples of a 4:2:2 chroma macroblock.</summary>
    private const int Chroma422Length = 128;

    /// <summary>The number of samples of a 4:2:0 chroma macroblock.</summary>
    private const int Chroma420Length = 64;

    /// <summary>The number of history lines of the vertical chroma filter.</summary>
    private const int HistoryLines = 4;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The mid-level offset of 8-bit samples.</summary>
    private const int Offset8 = 128;

    /// <summary>The mid-level offset of 16-bit samples.</summary>
    private const int Offset16 = 1 << 15;

    /// <summary>The mid-level offset of 5-bit samples.</summary>
    private const int Offset5 = 16;

    /// <summary>The mid-level offset of 6-bit samples.</summary>
    private const int Offset6 = 32;

    /// <summary>The mid-level offset of 10-bit samples.</summary>
    private const int Offset10 = 512;

    /// <summary>The mask of a 5-bit sample.</summary>
    private const int Mask5 = 0x1f;

    /// <summary>The mantissa bits of a single precision float.</summary>
    private const int SingleMantissaBits = 23;

    /// <summary>The exponent bias of a single precision float.</summary>
    private const int SingleExponentBias = 127;

    /// <summary>The implicit leading mantissa bit of a single precision float.</summary>
    private const int SingleLeadingBit = 0x800000;

    /// <summary>The mask of the stored mantissa of a single precision float.</summary>
    private const int SingleMantissaMask = 0x7fffff;

    /// <summary>The mask of the biased exponent of a single precision float.</summary>
    private const int SingleExponentMask = 0xff;

    /// <summary>The source pixel format.</summary>
    private readonly JpegXrNativeFormat _format;

    /// <summary>The internal color format of the main plane.</summary>
    private readonly JpegXrColorFormat _internal;

    /// <summary>The image width.</summary>
    private readonly int _width;

    /// <summary>The image height.</summary>
    private readonly int _height;

    /// <summary>The number of macroblock columns.</summary>
    private readonly int _macroblockWidth;

    /// <summary>The number of macroblock rows.</summary>
    private readonly int _macroblockHeight;

    /// <summary>The input shift of the main plane.</summary>
    private readonly int _shift;

    /// <summary>The input shift of the alpha plane.</summary>
    private readonly int _alphaShift;

    /// <summary>The full-resolution U samples of a subsampled plane, followed by the vertical filter history.</summary>
    private int[] _resU = [];

    /// <summary>The full-resolution V samples of a subsampled plane, followed by the vertical filter history.</summary>
    private int[] _resV = [];

    /// <summary>Initializes a new instance of the <see cref="JpegXrEncoderInput"/> class.</summary>
    /// <param name="format">The source pixel format.</param>
    /// <param name="internalFormat">The internal color format of the main plane.</param>
    /// <param name="size">The image width and height.</param>
    /// <param name="scaled">Whether the main and the alpha planes use scaled arithmetic.</param>
    internal JpegXrEncoderInput(JpegXrNativeFormat format, JpegXrColorFormat internalFormat, (int Width, int Height) size, (bool Main, bool Alpha) scaled)
    {
        _format = format;
        _internal = internalFormat;
        _width = size.Width;
        _height = size.Height;
        _macroblockWidth = (size.Width + MacroblockSize - 1) / MacroblockSize;
        _macroblockHeight = (size.Height + MacroblockSize - 1) / MacroblockSize;
        _shift = scaled.Main ? Number3 : 0;
        _alphaShift = scaled.Alpha ? Number3 : 0;
        if (internalFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422)
        {
            var length = (_macroblockWidth * MacroblockLength) + (HistoryLines * ChromaSize * _macroblockWidth);
            _resU = ArrayPool<int>.Shared.Rent(length);
            _resV = ArrayPool<int>.Shared.Rent(length);
            Array.Clear(_resU);
            Array.Clear(_resV);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_resU.Length != 0)
        {
            ArrayPool<int>.Shared.Return(_resU);
            ArrayPool<int>.Shared.Return(_resV);
            _resU = [];
            _resV = [];
        }
    }

    /// <summary>Converts one macroblock row of pixels into the current row buffers of the planes.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="stride">The source stride in bytes.</param>
    /// <param name="row">The macroblock row.</param>
    /// <param name="main">The main plane.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    internal void ReadRow(ReadOnlySpan<byte> pixels, int stride, int row, JpegXrEncoderPlane main, JpegXrEncoderPlane? alpha)
    {
        var first = row * MacroblockSize;
        var lines = Math.Min(MacroblockSize, _height - first);
        var subsampled = _resU.Length != 0;
        var planes = main.Row1;
        var y = planes[0].AsSpan(JpegXrEncoderPlane.Guard);
        var u = subsampled ? _resU.AsSpan() : planes[Math.Min(1, planes.Length - 1)].AsSpan(JpegXrEncoderPlane.Guard);
        var v = subsampled ? _resV.AsSpan() : planes[Math.Min(Number2, planes.Length - 1)].AsSpan(JpegXrEncoderPlane.Guard);
        var k = planes.Length > 3 ? planes[3].AsSpan(JpegXrEncoderPlane.Guard) : default;
        for (var line = 0; line < MacroblockSize; line++)
        {
            var source = pixels.Slice((first + Math.Min(line, lines - 1)) * stride, _format.RowSize(_width));
            ReadLine(source, line, y, u, v, k);
            if (alpha is not null)
            {
                ReadAlphaLine(source, line, alpha.Row1[0].AsSpan(JpegXrEncoderPlane.Guard));
            }
        }

        PadRow(y, u, v, k, alpha);
        if (subsampled)
        {
            Downsample(_resU, main.Row1[1], main.Row0[1], row);
            Downsample(_resV, main.Row1[2], main.Row0[2], row);
        }
    }

    /// <summary>Returns the position of a pixel in a row of full-resolution macroblocks.</summary>
    /// <param name="line">The line inside the macroblock row.</param>
    /// <param name="column">The column.</param>
    /// <returns>The position.</returns>
    private static int Position(int line, int column) =>
        ((column >> 4) << 8) + JpegXrSamples.Layout[(line * MacroblockSize) + (column & (MacroblockSize - 1))];

    /// <summary>Applies the forward reversible color transform.</summary>
    /// <param name="r">The red sample; becomes the negated U.</param>
    /// <param name="g">The green sample; becomes the Y.</param>
    /// <param name="b">The blue sample; becomes the V.</param>
    private static void ColorTransform(ref int r, ref int g, ref int b)
    {
        b -= r;
        r += ((b + 1) >> 1) - g;
        g += r >> 1;
    }

    /// <summary>Converts a single precision float to the internal float sample.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The sample.</returns>
    private static int FloatToPixel(float value)
    {
        if (value == 0)
        {
            return 0;
        }

        var bits = BitConverter.SingleToInt32Bits(value);
        var e = (bits >> SingleMantissaBits) & SingleExponentMask;
        var m = (bits & SingleMantissaMask) | SingleLeadingBit;
        if (e == 0)
        {
            m ^= SingleLeadingBit;
            e++;
        }

        var e1 = e - SingleExponentBias + FloatExponentBias;
        if (e1 <= 1)
        {
            if (e1 < 1)
            {
                m >>= 1 - e1;
            }

            e1 = (m & SingleLeadingBit) == 0 ? 0 : 1;
        }

        m &= SingleMantissaMask;
        var h = (e1 << FloatMantissaBits) + ((m + (1 << (SingleMantissaBits - FloatMantissaBits - 1))) >> (SingleMantissaBits - FloatMantissaBits));
        var s = bits >> 31;
        return (h ^ s) - s;
    }

    /// <summary>Reads a 32-bit float sample.</summary>
    /// <param name="source">The line.</param>
    /// <param name="index">The sample index.</param>
    /// <returns>The internal sample.</returns>
    private static int ReadFloat(ReadOnlySpan<byte> source, int index) =>
        FloatToPixel(BinaryPrimitives.ReadSingleLittleEndian(source[(index * sizeof(float))..]));

    /// <summary>Reads a 16-bit sample.</summary>
    /// <param name="source">The line.</param>
    /// <param name="index">The sample index.</param>
    /// <returns>The sample.</returns>
    private static int Read16(ReadOnlySpan<byte> source, int index) =>
        BinaryPrimitives.ReadUInt16LittleEndian(source[(index * sizeof(ushort))..]);

    /// <summary>Applies the chroma downsampling filter.</summary>
    /// <param name="d0">The sample two before.</param>
    /// <param name="d1">The sample one before.</param>
    /// <param name="d2">The center sample.</param>
    /// <param name="d3">The sample one after.</param>
    /// <param name="d4">The sample two after.</param>
    /// <returns>The filtered sample.</returns>
    private static int Filter(int d0, int d1, int d2, int d3, int d4) => ((((d1 + d2 + d3) << 2) + (d2 << 1) + d0 + d4 + Number8) >> 4);

    /// <summary>Repeats the last column of each channel of the current row up to the macroblock boundary.</summary>
    /// <param name="y">The Y channel.</param>
    /// <param name="u">The U channel.</param>
    /// <param name="v">The V channel.</param>
    /// <param name="k">The K channel of a CMYK image.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    private void PadRow(Span<int> y, Span<int> u, Span<int> v, Span<int> k, JpegXrEncoderPlane? alpha)
    {
        var channels = _internal switch
        {
            JpegXrColorFormat.YOnly => 1,
            JpegXrColorFormat.Cmyk => Number4,
            _ => Number3,
        };
        PadHorizontally(y);
        if (channels > 1)
        {
            PadHorizontally(u);
            PadHorizontally(v);
        }

        if (channels > Number3)
        {
            PadHorizontally(k);
        }

        if (alpha is not null)
        {
            PadHorizontally(alpha.Row1[0].AsSpan(JpegXrEncoderPlane.Guard));
        }
    }

    /// <summary>Converts one source line into the full-resolution channels.</summary>
    /// <param name="source">The line.</param>
    /// <param name="line">The line inside the macroblock row.</param>
    /// <param name="y">The Y channel.</param>
    /// <param name="u">The U channel.</param>
    /// <param name="v">The V channel.</param>
    /// <param name="k">The K channel of a CMYK image.</param>
    private void ReadLine(ReadOnlySpan<byte> source, int line, Span<int> y, Span<int> u, Span<int> v, Span<int> k)
    {
        var depth = _format.BitDepth;
        if (depth == JpegXrBitDepth.Bits1)
        {
            for (var c = 0; c < _width; c++)
            {
                y[Position(line, c)] = ((source[c >> 3] >> (Number7 - (c & Number7))) & 1) << _shift;
            }
        }
        else if (depth is JpegXrBitDepth.Bits5 or JpegXrBitDepth.Bits565 or JpegXrBitDepth.Bits10)
        {
            ReadPackedLine(source, line, y, u, v);
        }
        else
        {
            ReadSampleLine(source, line, y, u, v, k);
        }
    }

    /// <summary>Converts one line of a format with whole samples.</summary>
    /// <param name="source">The line.</param>
    /// <param name="line">The line inside the macroblock row.</param>
    /// <param name="y">The Y channel.</param>
    /// <param name="u">The U channel.</param>
    /// <param name="v">The V channel.</param>
    /// <param name="k">The K channel of a CMYK image.</param>
    private void ReadSampleLine(ReadOnlySpan<byte> source, int line, Span<int> y, Span<int> u, Span<int> v, Span<int> k)
    {
        var depth = _format.BitDepth;
        var samples = _format.BitsPerPixel / ByteBits / _format.ElementSize;
        var shift = _shift;
        var offset = depth switch
        {
            JpegXrBitDepth.Bits8 => Offset8 << shift,
            JpegXrBitDepth.Bits16 => Offset16 << shift,
            _ => 0,
        };
        var red = _format.Bgr ? Number2 : 0;
        var blue = Number2 - red;
        Span<int> s = stackalloc int[4];
        var count = _format.ColorFormat switch
        {
            JpegXrColorFormat.YOnly => 1,
            JpegXrColorFormat.Cmyk => Number4,
            _ => Number3,
        };
        for (var c = 0; c < _width; c++)
        {
            ReadSamples(source, c * samples, s[..count]);
            var position = Position(line, c);
            if (count == 1)
            {
                y[position] = s[0] - offset;
            }
            else if (count == Number3)
            {
                var r = s[red];
                var g = s[1];
                var b = s[blue];
                ColorTransform(ref r, ref g, ref b);
                u[position] = -r;
                v[position] = b;
                y[position] = g - offset;
            }
            else
            {
                var cy = s[0];
                var m = s[1];
                var ye = s[2];
                var kk = s[3];
                ye -= cy;
                cy += ((ye + 1) >> 1) - m;
                m += (cy >> 1) - kk;
                kk += (m + 1) >> 1;
                u[position] = cy;
                v[position] = -ye;
                k[position] = kk;
                y[position] = offset - m;
            }
        }
    }

    /// <summary>Reads the color samples of one pixel, shifted by the scaled arithmetic shift.</summary>
    /// <param name="source">The line.</param>
    /// <param name="first">The index of the first sample of the pixel.</param>
    /// <param name="s">The samples.</param>
    private void ReadSamples(ReadOnlySpan<byte> source, int first, Span<int> s)
    {
        var depth = _format.BitDepth;
        var shift = _shift;
        for (var i = 0; i < s.Length; i++)
        {
            var index = first + i;
            s[i] = depth switch
            {
                JpegXrBitDepth.Bits8 => source[index] << shift,
                JpegXrBitDepth.Bits16 => Read16(source, index) << shift,
                _ => ReadFloat(source, index) << shift,
            };
        }
    }

    /// <summary>Converts one line of a packed 16-bit or 32-bit RGB format.</summary>
    /// <param name="source">The line.</param>
    /// <param name="line">The line inside the macroblock row.</param>
    /// <param name="y">The Y channel.</param>
    /// <param name="u">The U channel.</param>
    /// <param name="v">The V channel.</param>
    private void ReadPackedLine(ReadOnlySpan<byte> source, int line, Span<int> y, Span<int> u, Span<int> v)
    {
        var shift = _shift;
        var depth = _format.BitDepth;
        var pixel = _format.BitsPerPixel / ByteBits;
        for (var c = 0; c < _width; c++)
        {
            var p = source[(c * pixel)..];
            int r;
            int g;
            int b;
            int offset;
            if (depth == JpegXrBitDepth.Bits5)
            {
                b = ((p[1] >> 2) & Mask5) << shift;
                g = ((p[0] >> 5) + ((p[1] & Number3) << 3)) << shift;
                r = (p[0] & Mask5) << shift;
                offset = Offset5 << shift;
            }
            else if (depth == JpegXrBitDepth.Bits565)
            {
                b = (p[1] >> 3) << (shift + 1);
                g = ((p[0] >> 5) + ((p[1] & Number7) << 3)) << shift;
                r = (p[0] & Mask5) << (shift + 1);
                offset = Offset6 << shift;
            }
            else
            {
                r = (p[0] + ((p[1] & Number3) << ByteBits)) << shift;
                g = ((p[1] >> 2) + ((p[2] & 0xf) << 6)) << shift;
                b = ((p[2] >> 4) + ((p[3] & 0x3f) << 4)) << shift;
                offset = Offset10 << shift;
            }

            ColorTransform(ref r, ref g, ref b);
            var position = Position(line, c);
            u[position] = -r;
            v[position] = b;
            y[position] = g - offset;
        }
    }

    /// <summary>Converts the alpha samples of one source line.</summary>
    /// <param name="source">The line.</param>
    /// <param name="line">The line inside the macroblock row.</param>
    /// <param name="a">The alpha channel.</param>
    private void ReadAlphaLine(ReadOnlySpan<byte> source, int line, Span<int> a)
    {
        var depth = _format.BitDepth;
        var samples = _format.BitsPerPixel / ByteBits / _format.ElementSize;
        var position = _format.ColorFormat == JpegXrColorFormat.Cmyk ? Number4 : Number3;
        var shift = _alphaShift;
        for (var c = 0; c < _width; c++)
        {
            var index = (c * samples) + position;
            a[Position(line, c)] = depth switch
            {
                JpegXrBitDepth.Bits8 => (source[index] - Offset8) << shift,
                JpegXrBitDepth.Bits16 => (Read16(source, index) - Offset16) << shift,
                _ => ReadFloat(source, index) << shift,
            };
        }
    }

    /// <summary>Repeats the last column of each line into the padding columns.</summary>
    /// <param name="channel">The channel.</param>
    private void PadHorizontally(Span<int> channel)
    {
        var last = _width - 1;
        var end = _macroblockWidth * MacroblockSize;
        if (last + 1 == end)
        {
            return;
        }

        for (var line = 0; line < MacroblockSize; line++)
        {
            var value = channel[Position(line, last)];
            for (var c = last + 1; c < end; c++)
            {
                channel[Position(line, c)] = value;
            }
        }
    }

    /// <summary>Downsamples one full-resolution chroma channel into the plane's row buffers.</summary>
    /// <param name="source">The full-resolution channel and the vertical filter history.</param>
    /// <param name="current">The plane's current row buffer of the channel.</param>
    /// <param name="previous">The plane's previous row buffer of the channel.</param>
    /// <param name="row">The macroblock row.</param>
    private void Downsample(int[] source, int[] current, int[] previous, int row)
    {
        var yuv422 = _internal == JpegXrColorFormat.Yuv422;
        DownsampleHorizontally(source, yuv422 ? current.AsSpan(JpegXrEncoderPlane.Guard) : source, yuv422);
        if (!yuv422)
        {
            DownsampleVertically(source, current.AsSpan(JpegXrEncoderPlane.Guard), previous.AsSpan(JpegXrEncoderPlane.Guard), row);
        }
    }

    /// <summary>Halves the horizontal resolution of a chroma channel.</summary>
    /// <param name="source">The full-resolution channel.</param>
    /// <param name="destination">The destination: the 4:2:2 row buffer, or the source itself for 4:2:0.</param>
    /// <param name="yuv422">Whether the destination is a 4:2:2 row buffer.</param>
    private void DownsampleHorizontally(ReadOnlySpan<int> source, Span<int> destination, bool yuv422)
    {
        var shift = yuv422 ? 1 : 0;
        var end = _macroblockWidth * MacroblockSize;
        var layout = JpegXrSamples.Layout;
        for (var line = 0; line < MacroblockSize; line++)
        {
            var row = line * MacroblockSize;
            var d0 = source[layout[row + Number2]];
            var d1 = source[layout[row + 1]];
            var d2 = source[layout[row]];
            var d3 = d1;
            var d4 = d0;
            var c = 0;
            for (; c + Number2 < end; c += Number2)
            {
                destination[((c >> 4) << (Number8 - shift)) + layout[row + ((c & Number15) >> shift)]] = Filter(d0, d1, d2, d3, d4);
                d0 = d2;
                d1 = d3;
                d2 = d4;
                d3 = source[Position(line, c + Number3)];
                d4 = source[Position(line, c + Number4)];
            }

            d4 = d2;
            destination[((c >> 4) << (Number8 - shift)) + layout[row + ((c & Number15) >> shift)]] = Filter(d0, d1, d2, d3, d4);
        }
    }

    /// <summary>Halves the vertical resolution of a horizontally downsampled chroma channel.</summary>
    /// <param name="source">The horizontally downsampled channel at full-resolution positions, followed by the filter history.</param>
    /// <param name="current">The current 4:2:0 row buffer.</param>
    /// <param name="previous">The previous 4:2:0 row buffer.</param>
    /// <param name="row">The macroblock row.</param>
    private void DownsampleVertically(Span<int> source, Span<int> current, Span<int> previous, int row)
    {
        var width = _macroblockWidth * ChromaSize;
        var history = source[(_macroblockWidth * MacroblockLength)..];
        var layout = JpegXrSamples.Layout;
        var layout420 = JpegXrSamples.Layout420;
        var last = row + 1 == _macroblockHeight;
        for (var c = 0; c < width; c++)
        {
            var mb = (c >> 3) << 8;
            var px = (c & Number7) << 1;
            var target = (c >> 3) << 6;
            var (d0, d1, d2, d3, d4) = FirstTaps(source, previous, c, row);
            var line = 0;
            for (; line < Number12; line += Number2)
            {
                current[target + layout420[((line >> 1) * ChromaSize) + (c & Number7)]] = Filter(d0, d1, d2, d3, d4);
                d0 = d2;
                d1 = d3;
                d2 = d4;
                d3 = source[mb + layout[((line + Number3) * MacroblockSize) + px]];
                d4 = source[mb + layout[((line + Number4) * MacroblockSize) + px]];
            }

            current[target + layout420[(Number6 * ChromaSize) + (c & Number7)]] = Filter(d0, d1, d2, d3, d4);
            d0 = d2;
            d1 = d3;
            d2 = d4;
            d3 = source[mb + layout[((line + Number3) * MacroblockSize) + px]];
            if (last)
            {
                d4 = d2;
                current[target + layout420[(Number7 * ChromaSize) + (c & Number7)]] = Filter(d0, d1, d2, d3, d4);
            }
            else
            {
                for (var i = 0; i < HistoryLines; i++)
                {
                    history[(i * width) + c] = source[mb + layout[((i + Number12) * MacroblockSize) + px]];
                }
            }
        }
    }

    /// <summary>Returns the filter taps of the first output line of a 4:2:0 chroma column, finishing the last line of the previous row first.</summary>
    /// <param name="source">The horizontally downsampled channel at full-resolution positions, followed by the filter history.</param>
    /// <param name="previous">The previous 4:2:0 row buffer.</param>
    /// <param name="c">The chroma column.</param>
    /// <param name="row">The macroblock row.</param>
    /// <returns>The five filter taps.</returns>
    private (int D0, int D1, int D2, int D3, int D4) FirstTaps(Span<int> source, Span<int> previous, int c, int row)
    {
        var width = _macroblockWidth * ChromaSize;
        var history = source[(_macroblockWidth * MacroblockLength)..];
        var layout = JpegXrSamples.Layout;
        var mb = (c >> 3) << 8;
        var px = (c & Number7) << 1;
        var top = source[mb + layout[px]];
        if (row == 0)
        {
            var second = source[mb + layout[(Number2 * MacroblockSize) + px]];
            var first = source[mb + layout[MacroblockSize + px]];
            return (second, first, top, first, second);
        }

        var h2 = history[(Number2 * width) + c];
        var h3 = history[(Number3 * width) + c];
        var target = ((c >> 3) << 6) + JpegXrSamples.Layout420[(Number7 * ChromaSize) + (c & Number7)];
        previous[target] = Filter(history[c], history[width + c], h2, h3, top);
        return (h2, h3, top, source[mb + layout[MacroblockSize + px]], source[mb + layout[(Number2 * MacroblockSize) + px]]);
    }
}
