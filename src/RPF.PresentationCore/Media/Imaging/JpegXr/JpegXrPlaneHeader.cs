// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, ReadImagePlaneHeader),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the header of one image plane of a JPEG XR codestream.</summary>
internal sealed class JpegXrPlaneHeader
{
    /// <summary>The flag of a DC band whose quantizers change per tile.</summary>
    internal const int DcVaries = 1;

    /// <summary>The flag of a lowpass band whose quantizers change per tile.</summary>
    internal const int LowpassVaries = 2;

    /// <summary>The flag of a highpass band whose quantizers change per tile.</summary>
    internal const int HighpassVaries = 4;

    /// <summary>The flag of a lowpass band with its own frame quantizers.</summary>
    internal const int LowpassIndependent = 0x200;

    /// <summary>The flag of a highpass band with its own frame quantizers.</summary>
    internal const int HighpassIndependent = 0x400;

    /// <summary>The largest number of channels a plane can have.</summary>
    internal const int MaximumChannels = 16;

    /// <summary>The width of the color format field.</summary>
    private const int FormatBits = 3;

    /// <summary>The mask of a two-bit quantizer channel mode.</summary>
    private const int ModeMask = 3;

    /// <summary>The width of the subband field.</summary>
    private const int SubbandBits = 4;

    /// <summary>The width of the chroma centering fields.</summary>
    private const int CenteringBits = 3;

    /// <summary>The width of the reserved nibbles.</summary>
    private const int NibbleBits = 4;

    /// <summary>The width of the mantissa and exponent fields.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of channels of the luma and chroma formats.</summary>
    private const int ColorChannels = 3;

    /// <summary>The number of channels of the CMYK format.</summary>
    private const int CmykChannels = 4;

    /// <summary>The position of the DC channel mode in the quantizer mode.</summary>
    private const int DcModeShift = 3;

    /// <summary>The position of the lowpass channel mode in the quantizer mode.</summary>
    private const int LowpassModeShift = 5;

    /// <summary>The position of the highpass channel mode in the quantizer mode.</summary>
    private const int HighpassModeShift = 7;

    /// <summary>The bits of the quantizer mode that hold the DC channel mode.</summary>
    private const int DcModeMask = 0x18;

    /// <summary>The bits of the quantizer mode that hold the lowpass channel mode.</summary>
    private const int LowpassModeMask = 0x60;

    /// <summary>Gets the internal color format.</summary>
    internal JpegXrColorFormat ColorFormat { get; private set; }

    /// <summary>Gets a value indicating whether the plane uses scaled arithmetic.</summary>
    internal bool ScaledArithmetic { get; private set; }

    /// <summary>Gets the bands present in the codestream.</summary>
    internal JpegXrSubband Subband { get; private set; }

    /// <summary>Gets the number of channels.</summary>
    internal int ChannelCount { get; private set; }

    /// <summary>Gets the mantissa length or the shift of the wide sample formats.</summary>
    internal int MantissaOrShift { get; private set; }

    /// <summary>Gets the exponent bias of the float sample format.</summary>
    internal int ExponentBias { get; private set; }

    /// <summary>Gets the quantizer mode flags.</summary>
    internal int QuantizerMode { get; private set; }

    /// <summary>Gets the frame DC quantizer indices.</summary>
    internal int[] DcIndices { get; } = new int[MaximumChannels];

    /// <summary>Gets the frame lowpass quantizer indices.</summary>
    internal int[] LowpassIndices { get; } = new int[MaximumChannels];

    /// <summary>Gets the frame highpass quantizer indices.</summary>
    internal int[] HighpassIndices { get; } = new int[MaximumChannels];

    /// <summary>Gets the channel mode of the frame DC quantizer.</summary>
    internal int DcMode => (QuantizerMode >> DcModeShift) & ModeMask;

    /// <summary>Gets the channel mode of the frame lowpass quantizer.</summary>
    internal int LowpassMode => (QuantizerMode >> LowpassModeShift) & ModeMask;

    /// <summary>Gets the channel mode of the frame highpass quantizer.</summary>
    internal int HighpassMode => (QuantizerMode >> HighpassModeShift) & ModeMask;

    /// <summary>Gets a value indicating whether the highpass band is absent.</summary>
    internal bool HighpassAbsent => Subband is JpegXrSubband.NoHighpass or JpegXrSubband.DcOnly;

    /// <summary>Reads a plane header.</summary>
    /// <param name="reader">The header reader, positioned on the plane header.</param>
    /// <param name="image">The image header.</param>
    /// <param name="alpha">Whether the plane is the alpha plane.</param>
    /// <returns>The plane header.</returns>
    /// <exception cref="FileFormatException">The header is invalid.</exception>
    internal static JpegXrPlaneHeader Read(JpegXrHeaderReader reader, JpegXrImageHeader image, bool alpha)
    {
        var header = new JpegXrPlaneHeader();
        var format = reader.ReadInt(FormatBits);
        if (format > (int)JpegXrColorFormat.NComponent || format == (int)JpegXrColorFormat.NComponent - 1)
        {
            throw JpegXrImageHeader.Invalid();
        }

        header.ColorFormat = (JpegXrColorFormat)format;
        header.ScaledArithmetic = reader.ReadBit();
        var subband = reader.ReadInt(SubbandBits);
        if (subband > (int)JpegXrSubband.DcOnly)
        {
            throw JpegXrImageHeader.Invalid();
        }

        header.Subband = (JpegXrSubband)subband;
        header.ReadChannels(reader);
        header.ReadSampleFormat(reader, image.BitDepth);
        header.ReadQuantizers(reader);
        reader.FlushToByte();
        if (alpha)
        {
            header.ColorFormat = JpegXrColorFormat.YOnly;
            header.ChannelCount = 1;
        }

        header.Validate(image.BitDepth);
        return header;
    }

    /// <summary>Reads the channel layout of the color format.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadChannels(JpegXrHeaderReader reader)
    {
        var format = ColorFormat;
        ChannelCount = format switch
        {
            JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv444 => ColorChannels,
            JpegXrColorFormat.NComponent => reader.ReadInt(NibbleBits) + 1,
            JpegXrColorFormat.Cmyk => CmykChannels,
            _ => 1,
        };

        // The chroma centering fields take one byte for every YUV layout; the component layout has one more nibble.
        if (format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv444)
        {
            _ = reader.Read(ByteBits);
        }
        else if (format == JpegXrColorFormat.NComponent)
        {
            _ = reader.Read(NibbleBits);
        }
    }

    /// <summary>Reads the parameters of the wide sample formats.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="bitDepth">The sample format.</param>
    private void ReadSampleFormat(JpegXrHeaderReader reader, JpegXrBitDepth bitDepth)
    {
        if (bitDepth is JpegXrBitDepth.Bits16 or JpegXrBitDepth.Bits16Signed or JpegXrBitDepth.Bits32 or JpegXrBitDepth.Bits32Signed or JpegXrBitDepth.Bits32Float)
        {
            MantissaOrShift = reader.ReadInt(ByteBits);
        }

        if (bitDepth == JpegXrBitDepth.Bits32Float)
        {
            ExponentBias = (sbyte)reader.ReadInt(ByteBits);
        }
    }

    /// <summary>Reads the frame quantizers and builds the quantizer mode.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadQuantizers(JpegXrHeaderReader reader)
    {
        var mode = reader.ReadBit() ? ReadFrameIndices(reader, DcIndices) << DcModeShift : DcVaries;
        if (Subband == JpegXrSubband.DcOnly)
        {
            mode |= LowpassIndependent;
        }
        else
        {
            mode = ReadLowpassMode(reader, mode);
            mode = Subband == JpegXrSubband.NoHighpass ? mode | HighpassIndependent : ReadHighpassMode(reader, mode);
        }

        if ((mode & (LowpassIndependent | HighpassIndependent)) == 0)
        {
            throw JpegXrImageHeader.Invalid();
        }

        QuantizerMode = mode;
    }

    /// <summary>Reads the frame lowpass quantizers, or takes the DC ones.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="mode">The quantizer mode so far.</param>
    /// <returns>The quantizer mode.</returns>
    private int ReadLowpassMode(JpegXrHeaderReader reader, int mode)
    {
        if (reader.ReadBit())
        {
            return mode + ((mode & DcVaries) << 1) + ((mode & DcModeMask) << 2);
        }

        mode += LowpassIndependent;
        return mode + (reader.ReadBit() ? ReadFrameIndices(reader, LowpassIndices) << LowpassModeShift : LowpassVaries);
    }

    /// <summary>Reads the frame highpass quantizers, or takes the lowpass ones.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="mode">The quantizer mode so far.</param>
    /// <returns>The quantizer mode.</returns>
    private int ReadHighpassMode(JpegXrHeaderReader reader, int mode)
    {
        if (reader.ReadBit())
        {
            return mode + ((mode & LowpassVaries) << 1) + ((mode & LowpassModeMask) << 2);
        }

        mode += HighpassIndependent;
        return mode + (reader.ReadBit() ? ReadFrameIndices(reader, HighpassIndices) << HighpassModeShift : HighpassVaries);
    }

    /// <summary>Reads the indices of one frame quantizer.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="indices">Receives the indices.</param>
    /// <returns>The channel mode.</returns>
    private int ReadFrameIndices(JpegXrHeaderReader reader, int[] indices) =>
        ChannelCount >= MaximumChannels ? 0 : JpegXrQuantizers.ReadIndices(reader, ChannelCount, indices);

    /// <summary>Checks the color format against the sample format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    private void Validate(JpegXrBitDepth bitDepth)
    {
        var packed = bitDepth is JpegXrBitDepth.Bits5 or JpegXrBitDepth.Bits10 or JpegXrBitDepth.Bits565;
        if (packed && ColorFormat is JpegXrColorFormat.Cmyk or JpegXrColorFormat.NComponent)
        {
            throw JpegXrImageHeader.Invalid();
        }
    }
}
