// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>Runs a shader that reads derivatives: the four pixels of every two by two quad run in step, so that dsx and dsy can difference their values.</summary>
/// <remarks>
/// The lanes of a quad advance together while they execute the same instruction. When control flow splits them, the lanes with the lowest
/// instruction index go first, which brings forward branches back together; a derivative differences the current register values of the
/// other lanes, as Direct3D leaves undefined. Pixels beyond the right and bottom edge of the surface run as helper lanes and are not written.
/// </remarks>
internal sealed class ShaderQuad
{
    /// <summary>The number of lanes of a quad.</summary>
    private const int LaneCount = 4;

    /// <summary>The number of pixels along one side of a quad.</summary>
    private const int QuadSide = 2;

    /// <summary>The most instructions one quad may execute, which stops a shader that never leaves a loop.</summary>
    private const int MaximumSteps = 1_048_576;

    /// <summary>The offset of a pixel centre from its corner.</summary>
    private const float Half = 0.5F;

    /// <summary>The number of bytes of an output pixel.</summary>
    private const int BytesPerPixel = ShaderSampler.BytesPerPixel;

    /// <summary>The lane that is the right neighbour of a left lane, and the lane below a top lane, as bits of the lane index.</summary>
    private const int HorizontalBit = 1;

    /// <summary>The bit of the lane index that tells the bottom row of the quad.</summary>
    private const int VerticalBit = 2;

    /// <summary>The machines of the lanes, ordered left to right and top to bottom.</summary>
    private readonly ShaderMachine[] _lanes = new ShaderMachine[LaneCount];

    /// <summary>The source values the lanes read for a derivative.</summary>
    private readonly Vector4[] _sources = new Vector4[LaneCount];

    /// <summary>The index of the next instruction of each lane, or a negative number when the lane has ended.</summary>
    private readonly int[] _pcs = new int[LaneCount];

    /// <summary>The shader.</summary>
    private readonly ShaderProgram _program;

    /// <summary>The width of the surface.</summary>
    private readonly int _width;

    /// <summary>Initializes a new instance of the <see cref="ShaderQuad"/> class.</summary>
    /// <param name="program">The shader.</param>
    /// <param name="constants">The constants the effect supplies.</param>
    /// <param name="samplers">The bound samplers.</param>
    /// <param name="width">The width of the surface.</param>
    private ShaderQuad(ShaderProgram program, ShaderConstants constants, ShaderSampler[] samplers, int width)
    {
        _program = program;
        _width = width;
        for (var lane = 0; lane < LaneCount; lane++)
        {
            _lanes[lane] = new(program, constants, samplers, width);
        }
    }

    /// <summary>Runs the shader for a range of rows in quads.</summary>
    /// <param name="program">The shader.</param>
    /// <param name="constants">The constants the effect supplies.</param>
    /// <param name="samplers">The bound samplers.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="rows">The first row, the row after the last one, and the height of the surface.</param>
    /// <param name="output">The output pixels, premultiplied, in blue, green, red, alpha byte order.</param>
    internal static void RenderRows(ShaderProgram program, ShaderConstants constants, ShaderSampler[] samplers, int width, (int First, int End, int Height) rows, byte[] output)
    {
        var quad = new ShaderQuad(program, constants, samplers, width);
        var inverseWidth = 1F / width;
        var inverseHeight = 1F / rows.Height;
        for (var top = rows.First & ~(QuadSide - 1); top < rows.End; top += QuadSide)
        {
            for (var left = 0; left < width; left += QuadSide)
            {
                quad.RunQuad(left, top, rows.Height, inverseWidth, inverseHeight);
                quad.Write(left, top, rows, output);
            }
        }
    }

    /// <summary>Runs the four lanes of one quad to the end of the shader.</summary>
    /// <param name="left">The column of the top left pixel.</param>
    /// <param name="top">The row of the top left pixel.</param>
    /// <param name="height">The height of the surface.</param>
    /// <param name="inverseWidth">The width of one pixel in texture coordinates.</param>
    /// <param name="inverseHeight">The height of one pixel in texture coordinates.</param>
    private void RunQuad(int left, int top, int height, float inverseWidth, float inverseHeight)
    {
        for (var lane = 0; lane < LaneCount; lane++)
        {
            var x = left + (lane & HorizontalBit);
            var y = top + ((lane & VerticalBit) >> 1);
            _lanes[lane].SetSurfaceHeight(height);
            _lanes[lane].BeginPixel(x, y, new((x + Half) * inverseWidth, (y + Half) * inverseHeight, 0, 1));
            _pcs[lane] = 0;
        }

        var steps = 0;
        while (steps < MaximumSteps && StepGroup())
        {
            steps++;
        }
    }

    /// <summary>Advances the lanes that are at the lowest instruction index by one instruction.</summary>
    /// <returns>Whether any lane is still running.</returns>
    private bool StepGroup()
    {
        var lowest = FindLowest();
        if (lowest < 0)
        {
            return false;
        }

        ref readonly var instruction = ref _program.Code[lowest];
        if (instruction.Opcode is ShaderOpcode.Dsx or ShaderOpcode.Dsy)
        {
            StepDerivative(in instruction, lowest);
            return true;
        }

        for (var lane = 0; lane < LaneCount; lane++)
        {
            if (IsRunning(lane) && _pcs[lane] == lowest)
            {
                _pcs[lane] = _lanes[lane].StepOnce(lowest);
            }
        }

        return true;
    }

    /// <summary>Finds the lowest instruction index of the lanes that are running.</summary>
    /// <returns>The index, or a negative number when no lane is running.</returns>
    private int FindLowest()
    {
        var lowest = int.MaxValue;
        for (var lane = 0; lane < LaneCount; lane++)
        {
            if (IsRunning(lane))
            {
                lowest = Math.Min(lowest, _pcs[lane]);
            }
        }

        return lowest == int.MaxValue ? -1 : lowest;
    }

    /// <summary>Runs a derivative for the lanes at an instruction: every lane reads its source first, then each lane differences with its neighbour.</summary>
    /// <param name="instruction">The dsx or dsy instruction.</param>
    /// <param name="index">The index of the instruction.</param>
    private void StepDerivative(in ShaderInstruction instruction, int index)
    {
        for (var lane = 0; lane < LaneCount; lane++)
        {
            _sources[lane] = _lanes[lane].FetchSource(in instruction.Sources.First);
        }

        var horizontal = instruction.Opcode == ShaderOpcode.Dsx;
        for (var lane = 0; lane < LaneCount; lane++)
        {
            if (IsRunning(lane) && _pcs[lane] == index)
            {
                _lanes[lane].WriteResult(in instruction, GetDifference(lane, horizontal));
                _pcs[lane] = index + 1;
            }
        }
    }

    /// <summary>Tells whether a lane has instructions left to run.</summary>
    /// <param name="lane">The lane.</param>
    /// <returns>Whether the lane is running.</returns>
    private bool IsRunning(int lane) => (uint)_pcs[lane] < (uint)_program.Code.Length && !_lanes[lane].IsDiscarded;

    /// <summary>Differences the fetched value of a lane with its neighbour in the quad.</summary>
    /// <param name="lane">The lane.</param>
    /// <param name="horizontal">Whether the neighbour is in the same row, otherwise it is in the same column.</param>
    /// <returns>The value of the right lane minus the left lane, or of the bottom lane minus the top lane.</returns>
    private Vector4 GetDifference(int lane, bool horizontal)
    {
        var first = horizontal ? lane & VerticalBit : lane & HorizontalBit;
        var step = horizontal ? HorizontalBit : VerticalBit;
        return _sources[first + step] - _sources[first];
    }

    /// <summary>Writes the pixels of the quad that lie in the surface and in the rows that are rendered.</summary>
    /// <param name="left">The column of the top left pixel.</param>
    /// <param name="top">The row of the top left pixel.</param>
    /// <param name="rows">The first row, the row after the last one, and the height of the surface.</param>
    /// <param name="output">The output pixels.</param>
    private void Write(int left, int top, (int First, int End, int Height) rows, byte[] output)
    {
        for (var lane = 0; lane < LaneCount; lane++)
        {
            var x = left + (lane & HorizontalBit);
            var y = top + ((lane & VerticalBit) >> 1);
            if (x >= _width || y < rows.First || y >= rows.End)
            {
                continue;
            }

            _lanes[lane].CopyColor(output.AsSpan(((y * _width) + x) * BytesPerPixel, BytesPerPixel));
        }
    }
}
