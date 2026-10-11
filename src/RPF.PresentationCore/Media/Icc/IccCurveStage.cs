// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Applies one tone curve, or the inverse of one tone curve, to each channel.</summary>
internal sealed class IccCurveStage : IIccStage
{
    /// <summary>The curve of each channel.</summary>
    private readonly IccCurve[] _curves;

    /// <summary>Whether each curve is inverted and the result clamped to the unit range.</summary>
    private readonly bool _inverse;

    /// <summary>Initializes a new instance of the <see cref="IccCurveStage"/> class.</summary>
    /// <param name="curves">The curve of each channel.</param>
    /// <param name="inverse">Whether to apply the inverse of each curve.</param>
    internal IccCurveStage(IccCurve[] curves, bool inverse)
    {
        _curves = curves;
        _inverse = inverse;
    }

    /// <inheritdoc/>
    public int InputChannels => _curves.Length;

    /// <inheritdoc/>
    public int OutputChannels => _curves.Length;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        int channels = _curves.Length;
        int total = count * channels;
        for (int i = 0; i < total; i += channels)
        {
            for (int c = 0; c < channels; c++)
            {
                output[i + c] = _inverse ? _curves[c].EvaluateInverse(input[i + c]) : _curves[c].Evaluate(input[i + c]);
            }
        }
    }
}
