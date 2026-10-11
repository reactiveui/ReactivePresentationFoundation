// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>The members that let a quad drive the machine one instruction at a time.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>Gets a value indicating whether the current pixel was discarded.</summary>
    internal bool IsDiscarded => _discarded;

    /// <summary>Sets the height of the surface, which texture level selection needs.</summary>
    /// <param name="height">The height in pixels.</param>
    internal void SetSurfaceHeight(int height) => _height = height;

    /// <summary>Prepares the machine for a pixel without running it.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="coordinate">The texture coordinate of the pixel.</param>
    internal void BeginPixel(int x, int y, Vector4 coordinate) => PreparePixel(x, y, coordinate);

    /// <summary>Executes one instruction of the current pixel.</summary>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction, or a negative number when the shader has ended.</returns>
    internal int StepOnce(int pc) => Step(in _code[pc], pc);

    /// <summary>Reads a source operand.</summary>
    /// <param name="operand">The operand.</param>
    /// <returns>The value with its swizzle and modifier applied.</returns>
    internal Vector4 FetchSource(in ShaderOperand operand) => Fetch(in operand);

    /// <summary>Writes the result of an instruction to its destination.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="result">The result.</param>
    internal void WriteResult(in ShaderInstruction instruction, Vector4 result) => Write(in instruction, result);

    /// <summary>Gets the colour the shader produced for the current pixel.</summary>
    /// <returns>The premultiplied colour, or transparent black when the pixel was discarded.</returns>
    internal Vector4 GetColor() => _discarded ? Vector4.Zero : _file[ShaderRegisterFile.ColorOutBase];

    /// <summary>Writes the colour of the current pixel as a premultiplied pixel.</summary>
    /// <param name="pixel">The four bytes to write.</param>
    internal void CopyColor(Span<byte> pixel) => WritePixel(pixel, GetColor());
}
