// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Connects a linearized gray channel to the D50 XYZ connection space, as a neutral colour of that luminance.</summary>
internal sealed class IccGrayStage : IIccStage
{
    /// <summary>The number of channels of the connection space.</summary>
    private const int Channels = 3;

    /// <summary>The D50 white point X.</summary>
    private const double WhiteX = 0.9642;

    /// <summary>The D50 white point Z.</summary>
    private const double WhiteZ = 0.8249;

    /// <summary>The offset of the third channel.</summary>
    private const int Third = 2;

    /// <summary>The lightness of white.</summary>
    private const double LightnessRange = 100;

    /// <summary>Whether the stage reads a gray channel and writes XYZ, rather than the reverse.</summary>
    private readonly bool _toXyz;

    /// <summary>Whether the gray value is the lightness of a Lab connection space rather than the luminance.</summary>
    private readonly bool _lightness;

    /// <summary>Initializes a new instance of the <see cref="IccGrayStage"/> class.</summary>
    /// <param name="toXyz">Whether to convert gray to XYZ.</param>
    /// <param name="lightness">Whether the gray value is L* divided by 100 rather than Y.</param>
    internal IccGrayStage(bool toXyz, bool lightness)
    {
        _toXyz = toXyz;
        _lightness = lightness;
    }

    /// <inheritdoc/>
    public int InputChannels => _toXyz ? 1 : Channels;

    /// <inheritdoc/>
    public int OutputChannels => _toXyz ? Channels : 1;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_toXyz)
            {
                (double x, double y, double z) = _lightness ? IccPcsStage.LabToXyz(input[i] * LightnessRange, 0, 0) : (WhiteX * input[i], input[i], WhiteZ * input[i]);
                output[i * Channels] = (float)x;
                output[(i * Channels) + 1] = (float)y;
                output[(i * Channels) + Third] = (float)z;
            }
            else
            {
                float y = input[(i * Channels) + 1];
                output[i] = _lightness ? (float)(IccPcsStage.XyzToLab(0, y, 0).L / LightnessRange) : y;
            }
        }
    }
}
