// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the tile headers of a JPEG XR image plane.</summary>
internal sealed partial class JpegXrPlane
{
    /// <summary>The width of the quantizer count fields.</summary>
    private const int CountBits = 4;

    /// <summary>Reads the DC quantizers of the current tile.</summary>
    /// <param name="reader">The DC reader.</param>
    internal void ReadTileHeaderDc(JpegXrBitReader reader)
    {
        if ((_header.QuantizerMode & JpegXrPlaneHeader.DcVaries) == 0)
        {
            return;
        }

        var tile = _tiles[_tileColumn];
        Span<int> indices = stackalloc int[JpegXrPlaneHeader.MaximumChannels];
        var channels = _header.ChannelCount;
        var mode = JpegXrQuantizers.ReadIndices(reader, channels, indices);
        JpegXrQuantizers.Format(indices, mode, channels, true, _header.ScaledArithmetic, tile.Dc, 1);
    }

    /// <summary>Reads the lowpass quantizers of the current tile.</summary>
    /// <param name="reader">The lowpass reader.</param>
    internal void ReadTileHeaderLowpass(JpegXrBitReader reader)
    {
        if (_header.Subband == JpegXrSubband.DcOnly || (_header.QuantizerMode & JpegXrPlaneHeader.LowpassVaries) == 0)
        {
            return;
        }

        var tile = _tiles[_tileColumn];
        tile.LowpassBits = 0;
        tile.LowpassCount = 1;
        if (reader.ReadBit())
        {
            tile.UseDcForLowpass();
            return;
        }

        tile.LowpassCount = reader.Read(CountBits) + 1;
        tile.LowpassBits = JpegXrQuantizers.SelectorBits(tile.LowpassCount);
        ReadTileQuantizers(reader, tile.LowpassCount, true, tile.Lowpass);
    }

    /// <summary>Reads the highpass quantizers of the current tile.</summary>
    /// <param name="reader">The highpass reader.</param>
    internal void ReadTileHeaderHighpass(JpegXrBitReader reader)
    {
        if (_header.HighpassAbsent || (_header.QuantizerMode & JpegXrPlaneHeader.HighpassVaries) == 0)
        {
            return;
        }

        var tile = _tiles[_tileColumn];
        tile.HighpassBits = 0;
        tile.HighpassCount = 1;
        if (reader.ReadBit())
        {
            tile.HighpassCount = tile.LowpassCount;
            tile.UseLowpassForHighpass(tile.HighpassCount);
            return;
        }

        tile.HighpassCount = reader.Read(CountBits) + 1;
        tile.HighpassBits = JpegXrQuantizers.SelectorBits(tile.HighpassCount);
        ReadTileQuantizers(reader, tile.HighpassCount, false, tile.Highpass);
    }

    /// <summary>Reads a number of quantizers of one band.</summary>
    /// <param name="reader">The band reader.</param>
    /// <param name="count">The number of quantizers.</param>
    /// <param name="shiftedChroma">Whether the chroma quantizers are not shifted.</param>
    /// <param name="values">The quantizer values of the band.</param>
    private void ReadTileQuantizers(JpegXrBitReader reader, int count, bool shiftedChroma, int[] values)
    {
        Span<int> indices = stackalloc int[JpegXrPlaneHeader.MaximumChannels];
        var channels = _header.ChannelCount;
        for (var i = 0; i < count; i++)
        {
            var mode = JpegXrQuantizers.ReadIndices(reader, channels, indices);
            JpegXrQuantizers.Format(indices, mode, channels, shiftedChroma, _header.ScaledArithmetic, values.AsSpan(i), JpegXrQuantizers.MaximumCount);
        }
    }
}
