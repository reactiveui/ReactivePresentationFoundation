// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Multiplies three channels by a 3x3 matrix and adds an offset.</summary>
internal sealed class IccMatrixStage : IIccStage
{
    /// <summary>The number of channels.</summary>
    private const int Channels = 3;

    /// <summary>The row-major matrix and then the three offsets, twelve values.</summary>
    private readonly float[] _values;

    /// <summary>Initializes a new instance of the <see cref="IccMatrixStage"/> class.</summary>
    /// <param name="matrix">The nine row-major matrix entries.</param>
    /// <param name="offset">The three offsets added after the multiplication.</param>
    internal IccMatrixStage(ReadOnlySpan<double> matrix, ReadOnlySpan<double> offset)
    {
        _values = new float[Channels * (Channels + 1)];
        for (int i = 0; i < Channels * Channels; i++)
        {
            _values[i] = (float)matrix[i];
        }

        for (int i = 0; i < Channels; i++)
        {
            _values[(Channels * Channels) + i] = (float)offset[i];
        }
    }

    /// <inheritdoc/>
    public int InputChannels => Channels;

    /// <inheritdoc/>
    public int OutputChannels => Channels;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        const int Second = 1;
        const int Third = 2;
        const int Row1 = 3;
        const int Row2 = 6;
        const int Offset = 9;
        ReadOnlySpan<float> v = _values;
        int total = count * Channels;
        for (int i = 0; i < total; i += Channels)
        {
            float a = input[i];
            float b = input[i + Second];
            float c = input[i + Third];
            output[i] = (v[0] * a) + (v[Second] * b) + (v[Third] * c) + v[Offset];
            output[i + Second] = (v[Row1] * a) + (v[Row1 + Second] * b) + (v[Row1 + Third] * c) + v[Offset + Second];
            output[i + Third] = (v[Row2] * a) + (v[Row2 + Second] * b) + (v[Row2 + Third] * c) + v[Offset + Third];
        }
    }

    /// <summary>Inverts a 3x3 matrix.</summary>
    /// <param name="m">The nine row-major entries.</param>
    /// <param name="inverse">Receives the nine row-major entries of the inverse.</param>
    /// <returns>Whether the matrix is invertible.</returns>
    internal static bool TryInvert(ReadOnlySpan<double> m, Span<double> inverse)
    {
        const int Row1 = 3;
        const int Row2 = 6;
        const int Third = 2;
        const int Fourth = 4;
        const int Fifth = 5;
        const int Seventh = 7;
        const int Eighth = 8;
        double c00 = (m[Fourth] * m[Eighth]) - (m[Fifth] * m[Seventh]);
        double c01 = (m[Fifth] * m[Row2]) - (m[Row1] * m[Eighth]);
        double c02 = (m[Row1] * m[Seventh]) - (m[Fourth] * m[Row2]);
        double determinant = (m[0] * c00) + (m[1] * c01) + (m[Third] * c02);
        if (determinant == 0 || !double.IsFinite(determinant))
        {
            return false;
        }

        inverse[0] = c00 / determinant;
        inverse[1] = ((m[Third] * m[Seventh]) - (m[1] * m[Eighth])) / determinant;
        inverse[Third] = ((m[1] * m[Fifth]) - (m[Third] * m[Fourth])) / determinant;
        inverse[Row1] = c01 / determinant;
        inverse[Fourth] = ((m[0] * m[Eighth]) - (m[Third] * m[Row2])) / determinant;
        inverse[Fifth] = ((m[Third] * m[Row1]) - (m[0] * m[Fifth])) / determinant;
        inverse[Row2] = c02 / determinant;
        inverse[Seventh] = ((m[1] * m[Row2]) - (m[0] * m[Seventh])) / determinant;
        inverse[Eighth] = ((m[0] * m[Fourth]) - (m[1] * m[Row1])) / determinant;
        return true;
    }
}
