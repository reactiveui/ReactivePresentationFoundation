// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, outputMBRow, outputNChannel and outputMBRowAlpha),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Writes the pixel rows of each JPEG XR output color format.</summary>
internal sealed partial class JpegXrPixelWriter
{
    /// <summary>The largest 5-bit sample.</summary>
    private const int Max5 = 31;

    /// <summary>The largest 6-bit sample.</summary>
    private const int Max6 = 63;

    /// <summary>The largest 10-bit sample.</summary>
    private const int Max10 = 1023;

    /// <summary>The position of the second sample of a 5-bit and 6-bit pixel.</summary>
    private const int GreenShift = 5;

    /// <summary>The position of the third sample of a 5-5-5 pixel.</summary>
    private const int Third555 = 10;

    /// <summary>The position of the third sample of a 5-6-5 pixel.</summary>
    private const int Third565 = 11;

    /// <summary>The position of the second sample of a 10-bit pixel.</summary>
    private const int Second101010 = 10;

    /// <summary>The position of the third sample of a 10-bit pixel.</summary>
    private const int Third101010 = 20;

    /// <summary>The highest bit of a byte.</summary>
    private const int ByteHighBit = 7;

    /// <summary>The number of channels of a CMYK pixel.</summary>
    private const int CmykChannels = 4;

    /// <summary>The position of the third channel of a pixel: V, or blue or red, or yellow.</summary>
    private const int ThirdPosition = 2;

    /// <summary>The position of the black channel of a CMYK pixel.</summary>
    private const int KeyPosition = 3;

    /// <summary>Converts the luma and chroma of a pixel to red, green and blue.</summary>
    /// <param name="y">The luma, with its bias.</param>
    /// <param name="u">The U chroma.</param>
    /// <param name="v">The V chroma.</param>
    /// <param name="red">Receives the red sample.</param>
    /// <param name="green">Receives the green sample.</param>
    /// <param name="blue">Receives the blue sample.</param>
    private static void ToRgb(int y, int u, int v, out int red, out int green, out int blue)
    {
        var r = -u;
        var g = y;
        var b = v;
        g -= r >> 1;
        r -= ((b + 1) >> 1) - g;
        b += r;
        red = r;
        green = g;
        blue = b;
    }

    /// <summary>Writes one row of red, green and blue samples.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteColorLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var y = primary.Row0[0];
        var u = _fullU ?? primary.Row0[1];
        var v = _fullV ?? primary.Row0[2];
        var size = _format.ElementSize;
        var pixel = _format.PixelSize;
        var bgr = _format.BitDepth == JpegXrBitDepth.Bits8 && _format.Bgr;
        var redOffset = bgr ? ThirdPosition * size : 0;
        var blueOffset = bgr ? 0 : ThirdPosition * size;
        var left = _image.ExtraLeft;
        var shift = _shift;
        for (var x = 0; x < _image.Width; x++)
        {
            var index = Position(line, x + left);
            ToRgb(y[index] + _bias, u[index], v[index], out var r, out var g, out var b);
            var start = x * pixel;
            WriteSample(target, start + redOffset, r >> shift);
            WriteSample(target, start + size, g >> shift);
            WriteSample(target, start + blueOffset, b >> shift);
        }
    }

    /// <summary>Writes one row of a packed 5-5-5, 5-6-5 or 10-10-10 format.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WritePackedLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var y = primary.Row0[0];
        var u = _fullU ?? primary.Row0[1];
        var v = _fullV ?? primary.Row0[2];
        var left = _image.ExtraLeft;
        var shift = _shift;
        var swapped = _image.RedBlueSwapped;
        var bitDepth = _format.BitDepth;
        for (var x = 0; x < _image.Width; x++)
        {
            var index = Position(line, x + left);
            ToRgb(y[index] + _bias, u[index], v[index], out var r, out var g, out var b);
            if (swapped)
            {
                (r, b) = (b, r);
            }

            if (bitDepth == JpegXrBitDepth.Bits5)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(
                    target[(x * sizeof(ushort))..],
                    (ushort)(Math.Clamp(r >> shift, 0, Max5) | (Math.Clamp(g >> shift, 0, Max5) << GreenShift) | (Math.Clamp(b >> shift, 0, Max5) << Third555)));
            }
            else if (bitDepth == JpegXrBitDepth.Bits565)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(
                    target[(x * sizeof(ushort))..],
                    (ushort)(Math.Clamp(r >> (shift + 1), 0, Max5) | (Math.Clamp(g >> shift, 0, Max6) << GreenShift) | (Math.Clamp(b >> (shift + 1), 0, Max5) << Third565)));
            }
            else
            {
                BinaryPrimitives.WriteUInt32LittleEndian(
                    target[(x * sizeof(uint))..],
                    (uint)(Math.Clamp(r >> shift, 0, Max10) | (Math.Clamp(g >> shift, 0, Max10) << Second101010) | (Math.Clamp(b >> shift, 0, Max10) << Third101010)));
            }
        }
    }

    /// <summary>Writes one row of cyan, magenta, yellow and black samples.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteCmykLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        if (primary.ChannelCount < CmykChannels)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var y = primary.Row0[0];
        var u = primary.Row0[1];
        var v = primary.Row0[2];
        var black = primary.Row0[3];
        var size = _format.ElementSize;
        var pixel = _format.PixelSize;
        var left = _image.ExtraLeft;
        var shift = _shift;
        var keyBias = _bias - _midpoint;
        for (var x = 0; x < _image.Width; x++)
        {
            var index = Position(line, x + left);
            var m = -y[index] + _midpoint;
            var c = u[index];
            var ye = -v[index];
            var k = black[index] + keyBias;
            k -= (m + 1) >> 1;
            m -= (c >> 1) - k;
            c -= ((ye + 1) >> 1) - m;
            ye += c;
            var start = x * pixel;
            WriteSample(target, start, c >> shift);
            WriteSample(target, start + size, m >> shift);
            WriteSample(target, start + (ThirdPosition * size), ye >> shift);
            WriteSample(target, start + (KeyPosition * size), k >> shift);
        }
    }

    /// <summary>Writes one row of shared exponent samples.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteRgbeLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var y = primary.Row0[0];
        var u = _fullU ?? primary.Row0[1];
        var v = _fullV ?? primary.Row0[2];
        var pixel = _format.PixelSize;
        var left = _image.ExtraLeft;
        var shift = _shift;
        for (var x = 0; x < _image.Width; x++)
        {
            var index = Position(line, x + left);
            ToRgb(y[index] + _rounding, u[index], v[index], out var r, out var g, out var b);
            JpegXrSamples.WriteRgbe(r >> shift, g >> shift, b >> shift, target.Slice(x * pixel, CmykChannels));
        }
    }

    /// <summary>Writes one row of independent channels.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteChannelLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var size = _format.ElementSize;
        var pixel = _format.PixelSize;
        var left = _image.ExtraLeft;
        var shift = _shift;
        var first = _firstElement * size;
        for (var ch = 0; ch < _channels; ch++)
        {
            var source = ChannelSource(primary, ch);
            var offset = first + (ch * size);
            for (var x = 0; x < _image.Width; x++)
            {
                WriteSample(target, (x * pixel) + offset, (source[Position(line, x + left)] + _bias) >> shift);
            }
        }
    }

    /// <summary>Returns the samples of a channel, interpolated when the chroma is subsampled.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The samples.</returns>
    private int[] ChannelSource(JpegXrPlane primary, int channel)
    {
        if (_fullU is not null && channel == 1)
        {
            return _fullU;
        }

        return _fullV is not null && channel == ThirdPosition ? _fullV : primary.Row0[channel];
    }

    /// <summary>Writes one row of a bilevel image.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteBilevelLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var y = primary.Row0[0];
        var left = _image.ExtraLeft;
        var threshold = _shift > 0 ? 1 << (_shift - 1) : 1;
        var black = _image.BlackWhite ? 1 : 0;
        target[.._format.RowSize(_image.Width)].Clear();
        for (var x = 0; x < _image.Width; x++)
        {
            var bit = (black + (y[Position(line, x + left)] >= threshold ? 1 : 0)) & 1;
            target[x >> 3] |= (byte)(bit << (ByteHighBit - (x & ByteHighBit)));
        }
    }

    /// <summary>Writes the alpha samples of one row.</summary>
    /// <param name="alpha">The alpha plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteAlphaLine(JpegXrPlane alpha, int line, Span<byte> target)
    {
        var source = alpha.Row0[0];
        var size = _format.ElementSize;
        var pixel = _format.PixelSize;
        var position = (_format.ColorFormat == JpegXrColorFormat.Cmyk ? CmykAlphaPosition : ColorAlphaPosition) * size;
        var left = _image.ExtraLeft;
        var shift = _shift;
        for (var x = 0; x < _image.Width; x++)
        {
            WriteSample(target, (x * pixel) + position, (source[Position(line, x + left)] + _alphaBias) >> shift);
        }
    }
}
