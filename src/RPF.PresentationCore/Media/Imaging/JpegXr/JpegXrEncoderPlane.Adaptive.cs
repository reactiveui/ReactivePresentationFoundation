// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Imaging;

/// <summary>Encodes adaptive quantizers for high depth RGB images.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>The change in quantizer index between adjacent brightness ranges.</summary>
    private const int BrightnessStep = 16;

    /// <summary>The selector currently mapped in the quantizer cache.</summary>
    private int _selector;

    /// <summary>Writes the nominal, dark and bright quantizer sets.</summary>
    /// <param name="band">The frequency band.</param>
    /// <param name="indices">The nominal channel indices.</param>
    /// <param name="chroma">The lowpass chroma override.</param>
    private void WriteAdaptiveSets(int band, int[] indices, int chroma)
    {
        var writer = _streams.Writer(_tileColumn, band);

        // One bit disables reuse of the previous band, followed by the four-bit count minus one.
        writer.Write(Number2, Number5);
        WriteQuantizerIndices(writer, indices, chroma);
        WriteQuantizerIndices(writer, indices, chroma, -BrightnessStep);
        WriteQuantizerIndices(writer, indices, chroma, BrightnessStep);
    }

    /// <summary>Selects both detail bands from the unquantized luminance DC coefficient.</summary>
    private void SelectQuantizers()
    {
        const int Midpoint = 32_768;
        const int DcGain = 128;
        const int DarkLimit = (3081 - Midpoint) * DcGain;
        const int BrightStart = (14_019 - Midpoint) * DcGain;
        var selector = Row0[0][MacroblockStart(0)] switch
        {
            < DarkLimit => 1,
            >= BrightStart => Number2,
            _ => 0,
        };
        _predictionDc[_predictionDc.Length - _settings.MacroblockWidth + _x] = selector;
        for (var band = JpegXrEncoderStreams.LowpassBand; band <= JpegXrEncoderStreams.HighpassBand; band++)
        {
            var writer = _streams.Writer(_tileColumn, band);
            writer.WriteBit(selector != 0);
            if (selector != 0)
            {
                writer.WriteBit(selector == Number2);
            }
        }

        if (_selector == selector)
        {
            return;
        }

        _selector = selector;
        var delta = selector switch
        {
            1 => -BrightnessStep,
            Number2 => BrightnessStep,
            _ => 0,
        };
        for (var ch = 0; ch < _settings.Channels; ch++)
        {
            var lp = ch == 0 ? _settings.DcIndices[0] : _settings.ChromaLowpassIndex;
            Remap(lp + delta, ch > 0 ? 0 : 1, _settings.Scaled, QuantizerIndex(1, ch));
            Remap(_settings.HighpassIndices[ch] + delta, 1, _settings.Scaled, QuantizerIndex(Number2, ch));
        }
    }

    /// <summary>Limits lowpass prediction to neighbors with the same quantizer.</summary>
    /// <param name="mode">The DC predictor direction.</param>
    /// <returns>The lowpass predictor direction.</returns>
    private int LowpassMode(int mode)
    {
        var index = _predictionDc.Length - _settings.MacroblockWidth + _x;
        return mode switch
        {
            FromLeft when !_settings.Adaptive || _predictionDc[index - 1] == _selector => FromLeft,
            FromTop when !_settings.Adaptive || _previousDc[index] == _selector => FromTop,
            _ => FromBoth,
        };
    }
}
