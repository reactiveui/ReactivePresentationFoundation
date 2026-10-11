// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Interpolates a colour lookup table with one, three or four input channels.</summary>
internal sealed class IccClutStage : IIccStage
{
    /// <summary>The largest number of output channels.</summary>
    private const int MaximumOutputs = 4;

    /// <summary>The smallest number of grid points along a channel.</summary>
    private const int MinimumPoints = 2;

    /// <summary>The number of input channels of a tetrahedral table.</summary>
    private const int Cube = 3;

    /// <summary>The number of grid points along each input channel, first channel first.</summary>
    private readonly int[] _grid;

    /// <summary>The number of table entries to skip to advance one grid point along each input channel.</summary>
    private readonly int[] _strides;

    /// <summary>The normalized table, first input channel varying slowest.</summary>
    private readonly float[] _table;

    /// <summary>The number of output channels.</summary>
    private readonly int _outputs;

    /// <summary>Initializes a new instance of the <see cref="IccClutStage"/> class.</summary>
    /// <param name="grid">The grid points along each input channel; each at least two.</param>
    /// <param name="outputs">The number of output channels.</param>
    /// <param name="table">The normalized table with exactly the product of the grid points times the outputs entries.</param>
    internal IccClutStage(int[] grid, int outputs, float[] table)
    {
        if (grid.Length is not (1 or Cube or MaximumOutputs) || outputs is < 1 or > MaximumOutputs)
        {
            throw new NotSupportedException("Only lookup tables with one, three or four inputs and one to four outputs are supported.");
        }

        long size = outputs;
        foreach (int points in grid)
        {
            if (points < MinimumPoints)
            {
                throw new FormatException("A lookup table needs at least two grid points.");
            }

            size *= points;
        }

        if (size != table.Length)
        {
            throw new FormatException("The lookup table size does not match its grid.");
        }

        _grid = grid;
        _outputs = outputs;
        _table = table;
        _strides = new int[grid.Length];
        int stride = outputs;
        for (int i = grid.Length - 1; i >= 0; i--)
        {
            _strides[i] = stride;
            stride *= grid[i];
        }
    }

    /// <inheritdoc/>
    public int InputChannels => _grid.Length;

    /// <inheritdoc/>
    public int OutputChannels => _outputs;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        int inputs = _grid.Length;
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<float> pixel = input.Slice(i * inputs, inputs);
            Span<float> result = output.Slice(i * _outputs, _outputs);
            if (inputs == 1)
            {
                Linear(pixel[0], result);
            }
            else if (inputs == Cube)
            {
                Tetrahedral(0, pixel, 0, result);
            }
            else
            {
                FourInputs(pixel, result);
            }
        }
    }

    /// <summary>Splits a normalized input into a grid cell and the position inside the cell.</summary>
    /// <param name="value">The normalized input.</param>
    /// <param name="points">The grid points along the channel.</param>
    /// <param name="cell">Receives the lower grid index of the cell.</param>
    /// <returns>The fraction inside the cell.</returns>
    private static float Locate(float value, int points, out int cell)
    {
        float clamped = float.IsNaN(value) ? 0 : Math.Clamp(value, 0F, 1F);
        float position = clamped * (points - 1);
        cell = (int)position;
        if (cell >= points - 1)
        {
            cell = points - MinimumPoints;
            return 1;
        }

        return position - cell;
    }

    /// <summary>Interpolates a table with one input channel.</summary>
    /// <param name="value">The input.</param>
    /// <param name="result">The output channels.</param>
    private void Linear(float value, Span<float> result)
    {
        float fraction = Locate(value, _grid[0], out int cell);
        int start = cell * _strides[0];
        for (int o = 0; o < _outputs; o++)
        {
            float low = _table[start + o];
            result[o] = low + (fraction * (_table[start + _strides[0] + o] - low));
        }
    }

    /// <summary>Interpolates a table with four inputs by blending two tetrahedral slices along the first channel.</summary>
    /// <param name="pixel">The four inputs.</param>
    /// <param name="result">The output channels.</param>
    private void FourInputs(ReadOnlySpan<float> pixel, Span<float> result)
    {
        float fraction = Locate(pixel[0], _grid[0], out int cell);
        Span<float> upper = stackalloc float[MaximumOutputs];
        Tetrahedral(cell * _strides[0], pixel[1..], 1, result);
        Tetrahedral((cell + 1) * _strides[0], pixel[1..], 1, upper);
        for (int o = 0; o < _outputs; o++)
        {
            result[o] += fraction * (upper[o] - result[o]);
        }
    }

    /// <summary>Interpolates three channels of the table tetrahedrally.</summary>
    /// <param name="slice">The table offset of the slice.</param>
    /// <param name="pixel">The three inputs.</param>
    /// <param name="first">The index of the first of the three input channels in the grid.</param>
    /// <param name="result">The output channels.</param>
    private void Tetrahedral(int slice, ReadOnlySpan<float> pixel, int first, Span<float> result)
    {
        const int Second = 1;
        const int Third = 2;
        float f1 = Locate(pixel[0], _grid[first], out int c1);
        float f2 = Locate(pixel[Second], _grid[first + Second], out int c2);
        float f3 = Locate(pixel[Third], _grid[first + Third], out int c3);
        int d1 = _strides[first];
        int d2 = _strides[first + Second];
        int d3 = _strides[first + Third];
        int origin = slice + (c1 * d1) + (c2 * d2) + (c3 * d3);
        if (f1 < f2)
        {
            (f1, f2) = (f2, f1);
            (d1, d2) = (d2, d1);
        }

        if (f2 < f3)
        {
            (f2, f3) = (f3, f2);
            (d2, d3) = (d3, d2);
        }

        if (f1 < f2)
        {
            (f1, f2) = (f2, f1);
            (d1, d2) = (d2, d1);
        }

        for (int o = 0; o < _outputs; o++)
        {
            float c0 = _table[origin + o];
            float v1 = _table[origin + d1 + o];
            float v2 = _table[origin + d1 + d2 + o];
            float v3 = _table[origin + d1 + d2 + d3 + o];
            result[o] = c0 + (f1 * (v1 - c0)) + (f2 * (v2 - v1)) + (f3 * (v3 - v2));
        }
    }
}
