// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, outputMBRow and outputMBRowAlpha),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts decoded JPEG XR macroblock rows to the samples of the container pixel format.</summary>
internal sealed partial class JpegXrPixelWriter
{
    /// <summary>The number of pixel rows of a macroblock row.</summary>
    private const int MacroblockSize = 16;

    /// <summary>The fractional bits of scaled arithmetic.</summary>
    private const int ScaledShift = 3;

    /// <summary>The rounding of scaled arithmetic in the color paths.</summary>
    private const int ColorRounding = 3;

    /// <summary>The rounding of scaled arithmetic in the alpha and 16-bit paths.</summary>
    private const int HalfRounding = 4;

    /// <summary>The midpoint of 8-bit samples.</summary>
    private const int Midpoint8 = 128;

    /// <summary>The midpoint of 16-bit samples.</summary>
    private const int Midpoint16 = 32_768;

    /// <summary>The midpoint of 5-bit samples.</summary>
    private const int Midpoint5 = 16;

    /// <summary>The midpoint of 6-bit samples.</summary>
    private const int Midpoint6 = 32;

    /// <summary>The midpoint of 10-bit samples.</summary>
    private const int Midpoint10 = 512;

    /// <summary>The element position of the alpha sample of a color pixel.</summary>
    private const int ColorAlphaPosition = 3;

    /// <summary>The element position of the alpha sample of a CMYK pixel.</summary>
    private const int CmykAlphaPosition = 4;

    /// <summary>The image header.</summary>
    private readonly JpegXrImageHeader _image;

    /// <summary>The container pixel format.</summary>
    private readonly JpegXrNativeFormat _format;

    /// <summary>The buffer that receives the pixels.</summary>
    private readonly byte[] _destination;

    /// <summary>The offset of the first row in the buffer.</summary>
    private readonly int _offset;

    /// <summary>The distance between two rows in the buffer.</summary>
    private readonly int _stride;

    /// <summary>The color format of the samples that are written.</summary>
    private readonly JpegXrColorFormat _output;

    /// <summary>The internal color format of the codestream.</summary>
    private readonly JpegXrColorFormat _internal;

    /// <summary>The scaled arithmetic shift.</summary>
    private readonly int _shift;

    /// <summary>The bias added to the luma or first channel.</summary>
    private readonly int _bias;

    /// <summary>The scaled arithmetic rounding of the color paths.</summary>
    private readonly int _rounding;

    /// <summary>The midpoint of the sample format, shifted by the scaled arithmetic.</summary>
    private readonly int _midpoint;

    /// <summary>The bias of the alpha samples.</summary>
    private readonly int _alphaBias;

    /// <summary>The mantissa length or shift of the wide sample formats.</summary>
    private readonly int _mantissaBits;

    /// <summary>The exponent bias of the float sample format.</summary>
    private readonly int _exponentBias;

    /// <summary>The number of channels the multichannel path writes.</summary>
    private readonly int _channels;

    /// <summary>The first element the multichannel path writes.</summary>
    private readonly int _firstElement;

    /// <summary>Whether the alpha plane is written into the pixels.</summary>
    private readonly bool _writeAlpha;

    /// <summary>Whether a gray image is replicated into the color samples.</summary>
    private readonly bool _grayToColor;

    /// <summary>The U samples interpolated to full resolution, or <see langword="null"/> when the chroma is not subsampled.</summary>
    private readonly int[]? _fullU;

    /// <summary>The V samples interpolated to full resolution.</summary>
    private readonly int[]? _fullV;

    /// <summary>Initializes a new instance of the <see cref="JpegXrPixelWriter"/> class.</summary>
    /// <param name="codestream">The codestream that is decoded.</param>
    /// <param name="format">The container pixel format.</param>
    /// <param name="destination">The buffer that receives the pixels.</param>
    /// <param name="offset">The offset of the first row in the buffer.</param>
    /// <param name="stride">The distance between two rows in the buffer.</param>
    /// <param name="planarAlpha">Whether the codestream is a planar alpha image written into the alpha samples.</param>
    /// <param name="wpf">Whether to use WPF chroma reconstruction.</param>
    internal JpegXrPixelWriter(JpegXrCodestream codestream, JpegXrNativeFormat format, byte[] destination, int offset, int stride, bool planarAlpha, bool wpf = false)
    {
        _wpf = wpf;
        _image = codestream.Image;
        _format = format;
        _destination = destination;
        _offset = offset;
        _stride = stride;
        var header = codestream.Primary;
        _internal = header.ColorFormat;
        _shift = header.ScaledArithmetic ? ScaledShift : 0;
        _mantissaBits = header.MantissaOrShift;
        _exponentBias = header.ExponentBias;
        var external = planarAlpha ? JpegXrColorFormat.YOnly : ExternalFormat(format.ColorFormat, header.ColorFormat, _image.SourceFormat);
        _output = header.ColorFormat == JpegXrColorFormat.YOnly ? JpegXrColorFormat.YOnly : external;
        _rounding = _shift != 0 ? ColorRounding : 0;
        _midpoint = Midpoint(format.BitDepth, _mantissaBits) << _shift;
        _bias = _midpoint + SampleRounding(format.BitDepth, _shift);
        _alphaBias = AlphaBias(format.BitDepth, _shift);
        _channels = external == JpegXrColorFormat.YOnly ? 1 : header.ChannelCount;
        _firstElement = planarAlpha ? (format.PixelSize / format.ElementSize) - 1 : 0;
        _writeAlpha = !planarAlpha && WritesAlpha(format, codestream);
        _grayToColor = !planarAlpha && ReplicatesGray(format, header);
        _fullU = FullChroma(_image, _internal, external);
        _fullV = _fullU is null ? null : new int[_fullU.Length];
    }

    /// <summary>Writes the pixels of one finished macroblock row.</summary>
    /// <param name="primary">The image plane, positioned after the row.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    /// <param name="row">The macroblock row.</param>
    internal void WriteRow(JpegXrPlane primary, JpegXrPlane? alpha, int row)
    {
        if (_fullU is not null)
        {
            Interpolate(primary, row);
        }

        var image = _image;
        for (var line = 0; line < MacroblockSize; line++)
        {
            var y = (row * MacroblockSize) + line - image.ExtraTop;
            if (y < 0 || y >= image.Height)
            {
                continue;
            }

            var target = _destination.AsSpan(_offset + (y * _stride));
            WriteLine(primary, line, target);
            if (_writeAlpha && alpha is not null)
            {
                WriteAlphaLine(alpha, line, target);
            }

            if (_grayToColor)
            {
                ReplicateGray(target);
            }
        }
    }

    /// <summary>Returns the color format the reference decoder writes for a container format.</summary>
    /// <param name="container">The color format of the container pixel format.</param>
    /// <param name="coded">The internal color format of the codestream.</param>
    /// <param name="source">The source color format of the codestream.</param>
    /// <returns>The written color format.</returns>
    private static JpegXrColorFormat ExternalFormat(JpegXrColorFormat container, JpegXrColorFormat coded, JpegXrColorFormat source)
    {
        if (source == JpegXrColorFormat.Rgbe)
        {
            return JpegXrColorFormat.Rgbe;
        }

        var external = CodedExternalFormat(container, coded);
        return source == JpegXrColorFormat.Rgb && external is not (JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent)
            ? JpegXrColorFormat.Rgb
            : external;
    }

    /// <summary>Returns the color format the reference decoder writes for a container format, before the source color format is applied.</summary>
    /// <param name="container">The color format of the container pixel format.</param>
    /// <param name="coded">The internal color format of the codestream.</param>
    /// <returns>The written color format.</returns>
    private static JpegXrColorFormat CodedExternalFormat(JpegXrColorFormat container, JpegXrColorFormat coded) => coded switch
    {
        JpegXrColorFormat.NComponent => JpegXrColorFormat.NComponent,
        JpegXrColorFormat.Cmyk when container is not (JpegXrColorFormat.YOnly or JpegXrColorFormat.Rgb) => JpegXrColorFormat.Cmyk,
        JpegXrColorFormat.Yuv422 when container == JpegXrColorFormat.Yuv420 => JpegXrColorFormat.Yuv422,
        JpegXrColorFormat.Yuv444 when container is JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv420 => JpegXrColorFormat.Yuv444,
        _ => container,
    };

    /// <summary>Returns the rounding added to the color samples of a sample format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <param name="shift">The scaled arithmetic shift.</param>
    /// <returns>The rounding.</returns>
    private static int SampleRounding(JpegXrBitDepth bitDepth, int shift)
    {
        if (shift == 0)
        {
            return 0;
        }

        return bitDepth == JpegXrBitDepth.Bits16 ? HalfRounding : ColorRounding;
    }

    /// <summary>Returns the bias added to the alpha samples of a sample format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <param name="shift">The scaled arithmetic shift.</param>
    /// <returns>The bias.</returns>
    private static int AlphaBias(JpegXrBitDepth bitDepth, int shift) =>
        (AlphaMidpoint(bitDepth) << shift) + (shift != 0 ? HalfRounding : 0);

    /// <summary>Returns whether the interleaved alpha plane is written into the pixels.</summary>
    /// <param name="format">The container pixel format.</param>
    /// <param name="codestream">The codestream.</param>
    /// <returns><see langword="true"/> when the format and the codestream both have alpha.</returns>
    private static bool WritesAlpha(JpegXrNativeFormat format, JpegXrCodestream codestream) =>
        format.HasAlpha && codestream.AlphaHeader is not null;

    /// <summary>Returns whether gray samples are copied into the three color channels.</summary>
    /// <param name="format">The container pixel format.</param>
    /// <param name="header">The plane header.</param>
    /// <returns><see langword="true"/> for a gray codestream in a color container format.</returns>
    private static bool ReplicatesGray(JpegXrNativeFormat format, JpegXrPlaneHeader header) =>
        format.ColorFormat == JpegXrColorFormat.Rgb && header.ColorFormat == JpegXrColorFormat.YOnly;

    /// <summary>Allocates the full resolution chroma buffer when subsampled chroma is written at full resolution.</summary>
    /// <param name="image">The image header.</param>
    /// <param name="coded">The internal color format.</param>
    /// <param name="external">The written color format.</param>
    /// <returns>The buffer, or <see langword="null"/> when the chroma is written as coded.</returns>
    private static int[]? FullChroma(JpegXrImageHeader image, JpegXrColorFormat coded, JpegXrColorFormat external)
    {
        var resolutionChange = external != JpegXrColorFormat.YOnly
            && ((coded == JpegXrColorFormat.Yuv420 && external != JpegXrColorFormat.Yuv420)
                || (coded == JpegXrColorFormat.Yuv422 && external != JpegXrColorFormat.Yuv422));
        return resolutionChange
            ? new int[JpegXrInverseTransform.Guard + ((image.CodedWidth / MacroblockSize) * JpegXrBlockTransform.MacroblockLength)]
            : null;
    }

    /// <summary>Returns the midpoint of the samples of a sample format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <param name="mantissaBits">The shift of the 16-bit format.</param>
    /// <returns>The midpoint.</returns>
    private static int Midpoint(JpegXrBitDepth bitDepth, int mantissaBits) => bitDepth switch
    {
        JpegXrBitDepth.Bits8 => Midpoint8,
        JpegXrBitDepth.Bits16 => Midpoint16 >> mantissaBits,
        JpegXrBitDepth.Bits5 => Midpoint5,
        JpegXrBitDepth.Bits565 => Midpoint6,
        JpegXrBitDepth.Bits10 => Midpoint10,
        _ => 0,
    };

    /// <summary>Returns the midpoint of the alpha samples of a sample format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <returns>The midpoint.</returns>
    private static int AlphaMidpoint(JpegXrBitDepth bitDepth) => bitDepth switch
    {
        JpegXrBitDepth.Bits8 => Midpoint8,
        JpegXrBitDepth.Bits16 => Midpoint16,
        _ => 0,
    };

    /// <summary>Returns the position of a coded pixel in its macroblock row buffer.</summary>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="column">The coded pixel column.</param>
    /// <returns>The buffer position, after the guard.</returns>
    private static int Position(int line, int column) =>
        JpegXrInverseTransform.Guard + ((column >> 4) << 8) + JpegXrSamples.Layout[(line << 4) + (column & (MacroblockSize - 1))];

    /// <summary>Writes one pixel row.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var bitDepth = _format.BitDepth;
        if (bitDepth == JpegXrBitDepth.Bits1)
        {
            WriteBilevelLine(primary, line, target);
        }
        else if (bitDepth is JpegXrBitDepth.Bits5 or JpegXrBitDepth.Bits565 or JpegXrBitDepth.Bits10)
        {
            WritePackedLine(primary, line, target);
        }
        else
        {
            WriteSampleLine(primary, line, target);
        }
    }

    /// <summary>Writes one pixel row of a format with one or more elements per sample.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="line">The pixel row inside the macroblock row.</param>
    /// <param name="target">The output row.</param>
    private void WriteSampleLine(JpegXrPlane primary, int line, Span<byte> target)
    {
        var output = _output;
        if (output == JpegXrColorFormat.Rgb)
        {
            WriteColorLine(primary, line, target);
        }
        else if (output == JpegXrColorFormat.Cmyk)
        {
            WriteCmykLine(primary, line, target);
        }
        else if (output == JpegXrColorFormat.Rgbe)
        {
            WriteRgbeLine(primary, line, target);
        }
        else if (output is JpegXrColorFormat.YOnly or JpegXrColorFormat.Yuv444 or JpegXrColorFormat.NComponent)
        {
            WriteChannelLine(primary, line, target);
        }
        else
        {
            throw JpegXrImageHeader.Invalid();
        }
    }

    /// <summary>Writes one sample, after the scaled arithmetic shift, in the container sample format.</summary>
    /// <param name="target">The output row.</param>
    /// <param name="position">The byte position of the sample.</param>
    /// <param name="value">The sample.</param>
    private void WriteSample(Span<byte> target, int position, int value)
    {
        var bitDepth = _format.BitDepth;
        if (bitDepth == JpegXrBitDepth.Bits8)
        {
            target[position] = (byte)Math.Clamp(value, 0, byte.MaxValue);
        }
        else if (bitDepth == JpegXrBitDepth.Bits16)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(target[position..], (ushort)Math.Clamp(value << _mantissaBits, 0, ushort.MaxValue));
        }
        else if (bitDepth == JpegXrBitDepth.Bits16Signed)
        {
            BinaryPrimitives.WriteInt16LittleEndian(target[position..], (short)Math.Clamp(value << _mantissaBits, short.MinValue, short.MaxValue));
        }
        else if (bitDepth == JpegXrBitDepth.Bits16Float)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(target[position..], JpegXrSamples.ToHalf(value));
        }
        else if (bitDepth is JpegXrBitDepth.Bits32 or JpegXrBitDepth.Bits32Signed)
        {
            BinaryPrimitives.WriteInt32LittleEndian(target[position..], value << _mantissaBits);
        }
        else if (bitDepth == JpegXrBitDepth.Bits32Float)
        {
            BinaryPrimitives.WriteSingleLittleEndian(target[position..], JpegXrSamples.ToSingle(value, _exponentBias, _mantissaBits));
        }
        else
        {
            throw JpegXrImageHeader.Invalid();
        }
    }

    /// <summary>Copies the first sample of each pixel into the second and third.</summary>
    /// <param name="target">The output row.</param>
    private void ReplicateGray(Span<byte> target)
    {
        var size = _format.ElementSize;
        var pixel = _format.PixelSize;
        var width = _image.Width;
        for (var x = 0; x < width; x++)
        {
            var sample = target.Slice(x * pixel, size);
            sample.CopyTo(target[((x * pixel) + size)..]);
            sample.CopyTo(target[((x * pixel) + size + size)..]);
        }
    }
}
