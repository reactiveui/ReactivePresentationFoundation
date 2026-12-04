// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace RPF.Presentation.Shaders;

/// <summary>Runs a precompiled pixel shader for the pixels of a range of rows. One machine is used by one thread at a time.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>The most instructions one pixel may execute, which stops a shader that never leaves a loop.</summary>
    private const int MaximumExecutedInstructions = 1_048_576;

    /// <summary>The largest depth of nested subroutine calls.</summary>
    private const int MaximumCallDepth = 16;

    /// <summary>The largest depth of nested loops.</summary>
    private const int MaximumLoopDepth = 8;

    /// <summary>The write mask bit of the first component.</summary>
    private const int MaskX = 1;

    /// <summary>The write mask bit of the second component.</summary>
    private const int MaskY = 2;

    /// <summary>The write mask bit of the third component.</summary>
    private const int MaskZ = 4;

    /// <summary>The write mask bit of the fourth component.</summary>
    private const int MaskW = 8;

    /// <summary>The value of one half.</summary>
    private const float Half = 0.5F;

    /// <summary>The value of two.</summary>
    private const float Two = 2F;

    /// <summary>The factor that converts a float channel to a byte.</summary>
    private const float ChannelScale = 255F;

    /// <summary>The number of bytes of an output pixel.</summary>
    private const int BytesPerPixel = ShaderSampler.BytesPerPixel;

    /// <summary>The write masks as component selectors for conditional selection.</summary>
    private static readonly Vector4[] MaskSelectors = CreateMaskSelectors();

    /// <summary>The register file: temporaries, inputs, texture coordinates, outputs and constants.</summary>
    private readonly Vector4[] _file = new Vector4[ShaderRegisterFile.Size];

    /// <summary>The integer constant registers.</summary>
    private readonly Vector4[] _ints = new Vector4[ShaderRegisterFile.IntCount];

    /// <summary>The boolean constant registers.</summary>
    private readonly bool[] _bools = new bool[ShaderRegisterFile.BoolCount];

    /// <summary>The bound samplers.</summary>
    private readonly ShaderSampler[] _samplers;

    /// <summary>The executable instructions.</summary>
    private readonly ShaderInstruction[] _code;

    /// <summary>The slots that receive the texture coordinate of the pixel.</summary>
    private readonly int[] _coordinateSlots;

    /// <summary>The number of temporary registers to clear before each pixel.</summary>
    private readonly int _temporaryCount;

    /// <summary>The width of the surface in pixels.</summary>
    private readonly int _width;

    /// <summary>The return indices of the active subroutine calls.</summary>
    private readonly int[] _callStack = new int[MaximumCallDepth];

    /// <summary>The index of the first instruction of the body of each active loop.</summary>
    private readonly int[] _loopStarts = new int[MaximumLoopDepth];

    /// <summary>The iterations that are still to run in each active loop.</summary>
    private readonly int[] _loopRemaining = new int[MaximumLoopDepth];

    /// <summary>The value that the loop counter grows by at each iteration of each active loop.</summary>
    private readonly int[] _loopSteps = new int[MaximumLoopDepth];

    /// <summary>The loop counter of the enclosing loop of each active loop, which is restored when the loop ends.</summary>
    private readonly int[] _loopOuterCounters = new int[MaximumLoopDepth];

    /// <summary>The height of the surface in pixels, known once rows are rendered.</summary>
    private int _height = 1;

    /// <summary>The current value of the loop counter register.</summary>
    private int _loopCounter;

    /// <summary>The number of active subroutine calls.</summary>
    private int _callDepth;

    /// <summary>The number of active loops.</summary>
    private int _loopDepth;

    /// <summary>Whether the current pixel was discarded.</summary>
    private bool _discarded;

    /// <summary>Initializes a new instance of the <see cref="ShaderMachine"/> class.</summary>
    /// <param name="program">The shader.</param>
    /// <param name="constants">The constants the effect supplies.</param>
    /// <param name="samplers">The bound samplers, indexed by sampler register.</param>
    /// <param name="width">The width of the surface in pixels.</param>
    internal ShaderMachine(ShaderProgram program, ShaderConstants constants, ShaderSampler[] samplers, int width)
    {
        _code = program.Code;
        _samplers = samplers;
        _width = width;
        _temporaryCount = CountTemporaries(program.Code);
        _coordinateSlots = FindCoordinateSlots(program);
        LoadConstants(program, constants);
        _file[ShaderRegisterFile.MiscBase + 1] = Vector4.One;
    }

    /// <summary>Runs the shader for a range of rows.</summary>
    /// <param name="firstRow">The first row.</param>
    /// <param name="endRow">The row after the last one.</param>
    /// <param name="height">The height of the whole surface in pixels.</param>
    /// <param name="output">The output pixels, premultiplied, in blue, green, red, alpha byte order.</param>
    internal void RenderRows(int firstRow, int endRow, int height, byte[] output)
    {
        _height = height;
        var inverseWidth = 1F / _width;
        var inverseHeight = 1F / height;
        for (var y = firstRow; y < endRow; y++)
        {
            var v = (y + Half) * inverseHeight;
            var offset = y * _width * BytesPerPixel;
            for (var x = 0; x < _width; x++)
            {
                var color = ShadePixel(x, y, new((x + Half) * inverseWidth, v, 0, 1));
                WritePixel(output.AsSpan(offset, BytesPerPixel), color);
                offset += BytesPerPixel;
            }
        }
    }

    /// <summary>Creates the component selectors for each write mask.</summary>
    /// <returns>The selectors, indexed by write mask.</returns>
    private static Vector4[] CreateMaskSelectors()
    {
        var selectors = new Vector4[ShaderTokens.FullWriteMask + 1];
        var on = BitConverter.Int32BitsToSingle(-1);
        for (var mask = 0; mask < selectors.Length; mask++)
        {
            selectors[mask] = new(
                (mask & MaskX) != 0 ? on : 0,
                (mask & MaskY) != 0 ? on : 0,
                (mask & MaskZ) != 0 ? on : 0,
                (mask & MaskW) != 0 ? on : 0);
        }

        return selectors;
    }

    /// <summary>Counts the temporary registers that a shader names.</summary>
    /// <param name="code">The instructions.</param>
    /// <returns>The highest temporary register number plus one.</returns>
    private static int CountTemporaries(ShaderInstruction[] code)
    {
        var count = 0;
        foreach (var instruction in code)
        {
            if (instruction.Destination.Type == ShaderRegisterType.Temp)
            {
                count = Math.Max(count, instruction.Destination.Index + 1);
            }
        }

        return count;
    }

    /// <summary>Finds the registers that hold the texture coordinate of the pixel.</summary>
    /// <param name="program">The shader.</param>
    /// <returns>The slots.</returns>
    private static int[] FindCoordinateSlots(ShaderProgram program)
    {
        if (program.Major < ShaderTokens.ShaderModelThree)
        {
            return [ShaderRegisterFile.TextureBase];
        }

        var slots = new List<int>();
        for (var i = 0; i < ShaderRegisterFile.InputCount; i++)
        {
            if (program.InputUsages[i] == ShaderProgram.TexCoordUsage && program.InputUsageIndices[i] == 0)
            {
                slots.Add(ShaderRegisterFile.InputBase + i);
            }
        }

        return slots.ToArray();
    }

    /// <summary>Converts a colour to a premultiplied pixel.</summary>
    /// <param name="pixel">The four bytes to write.</param>
    /// <param name="color">The colour.</param>
    private static void WritePixel(Span<byte> pixel, Vector4 color)
    {
        var clamped = Vector4.Clamp(color, Vector4.Zero, Vector4.One);
        var limited = Vector4.Min(clamped, new(clamped.W, clamped.W, clamped.W, 1));
        var scaled = (limited * ChannelScale) + new Vector4(Half);
        pixel[0] = (byte)scaled.Z;
        pixel[1] = (byte)scaled.Y;
        pixel[2] = (byte)scaled.X;
        pixel[ShaderSampler.BytesPerPixel - 1] = (byte)scaled.W;
    }

    /// <summary>Applies a source modifier.</summary>
    /// <param name="value">The value.</param>
    /// <param name="modifier">The modifier.</param>
    /// <returns>The modified value.</returns>
    private static Vector4 Modify(Vector4 value, ShaderSourceModifier modifier) => modifier switch
    {
        ShaderSourceModifier.Negate => -value,
        ShaderSourceModifier.Bias => value - new Vector4(Half),
        ShaderSourceModifier.BiasNegate => -(value - new Vector4(Half)),
        ShaderSourceModifier.Sign => (value - new Vector4(Half)) * Two,
        ShaderSourceModifier.SignNegate => -((value - new Vector4(Half)) * Two),
        ShaderSourceModifier.Complement => Vector4.One - value,
        ShaderSourceModifier.Times2 => value * Two,
        ShaderSourceModifier.Times2Negate => -(value * Two),
        ShaderSourceModifier.Absolute => Vector4.Abs(value),
        ShaderSourceModifier.AbsoluteNegate => -Vector4.Abs(value),
        _ => value,
    };

    /// <summary>Copies the constants of the shader and of the effect into the register file.</summary>
    /// <param name="program">The shader.</param>
    /// <param name="constants">The constants the effect supplies.</param>
    private void LoadConstants(ShaderProgram program, ShaderConstants constants)
    {
        for (var i = 0; i < ShaderRegisterFile.ConstCount; i++)
        {
            if (program.FloatDefined[i])
            {
                _file[ShaderRegisterFile.ConstBase + i] = program.FloatDefaults[i];
            }

            if (constants.FloatSet[i])
            {
                _file[ShaderRegisterFile.ConstBase + i] = constants.Floats[i];
            }
        }

        for (var i = 0; i < ShaderRegisterFile.IntCount; i++)
        {
            _ints[i] = constants.IntSet[i] ? constants.Ints[i] : program.IntDefaults[i];
            _bools[i] = constants.BoolSet[i] ? constants.Bools[i] : program.BoolDefaults[i];
        }
    }

    /// <summary>Runs the shader for one pixel.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="coordinate">The texture coordinate of the pixel.</param>
    /// <returns>The premultiplied colour, or transparent black when the pixel was discarded.</returns>
    private Vector4 ShadePixel(int x, int y, Vector4 coordinate)
    {
        PreparePixel(x, y, coordinate);
        Run();
        return GetColor();
    }

    /// <summary>Resets the registers for one pixel.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="coordinate">The texture coordinate of the pixel.</param>
    private void PreparePixel(int x, int y, Vector4 coordinate)
    {
        _file.AsSpan(ShaderRegisterFile.TempBase, _temporaryCount).Clear();
        _file[ShaderRegisterFile.ColorOutBase] = Vector4.Zero;
        _file[ShaderRegisterFile.PredicateSlot] = Vector4.Zero;
        _file[ShaderRegisterFile.MiscBase] = new(x, y, 0, 1);
        foreach (var slot in _coordinateSlots)
        {
            _file[slot] = coordinate;
        }

        _callDepth = 0;
        _loopDepth = 0;
        _loopCounter = 0;
        _discarded = false;
    }

    /// <summary>Executes the instructions of the current pixel.</summary>
    private void Run()
    {
        var code = _code;
        var pc = 0;
        var executed = 0;
        while ((uint)pc < (uint)code.Length && executed < MaximumExecutedInstructions)
        {
            executed++;
            pc = Step(in code[pc], pc);
            if (pc < 0 || _discarded)
            {
                return;
            }
        }
    }

    /// <summary>Executes one instruction.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction, or a negative number when the shader has ended.</returns>
    private int Step(in ShaderInstruction instruction, int pc)
    {
        var family = instruction.Family;
        if (family == ShaderOpFamily.None)
        {
            return instruction.Opcode == ShaderOpcode.Label && _callDepth == 0 ? -1 : pc + 1;
        }

        if (family is ShaderOpFamily.Branch or ShaderOpFamily.Loop or ShaderOpFamily.Call)
        {
            return instruction.IsPredicated && !IsPredicateTrue(instruction.Predicate) ? pc + 1 : ExecuteFlow(in instruction, pc);
        }

        ExecuteData(in instruction);
        return pc + 1;
    }

    /// <summary>Executes an instruction that computes a value, or samples a texture.</summary>
    /// <param name="instruction">The instruction.</param>
    private void ExecuteData(in ShaderInstruction instruction)
    {
        if (instruction.Family == ShaderOpFamily.Texture)
        {
            ExecuteTexture(in instruction);
            return;
        }

        Write(in instruction, Compute(in instruction));
    }

    /// <summary>Reads a source operand with its swizzle and modifier applied.</summary>
    /// <param name="operand">The operand.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector4 Fetch(in ShaderOperand operand) => Fetch(in operand, 0);

    /// <summary>Reads a source operand that is a number of registers after the one it names.</summary>
    /// <param name="operand">The operand.</param>
    /// <param name="offset">The number of registers to move on.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector4 Fetch(in ShaderOperand operand, int offset)
    {
        var slot = operand.Slot + offset;
        if (operand.IsRelative)
        {
            slot = Math.Clamp(slot + _loopCounter, 0, ShaderRegisterFile.Size - 1);
        }

        var value = _file[slot];
        if (operand.Components != ShaderTokens.IdentitySwizzle)
        {
            value = Vector128.Shuffle(value.AsVector128(), operand.Shuffle).AsVector4();
        }

        return operand.Modifier == ShaderSourceModifier.None ? value : Modify(value, operand.Modifier);
    }

    /// <summary>Reads the predicate register through the swizzle and inversion of a predicate operand.</summary>
    /// <param name="predicate">The predicate operand.</param>
    /// <returns>A vector whose components have every bit set where the predicate holds.</returns>
    private Vector128<float> GetPredicateMask(in ShaderOperand predicate)
    {
        var value = _file[ShaderRegisterFile.PredicateSlot].AsVector128();
        if (predicate.Components != ShaderTokens.IdentitySwizzle)
        {
            value = Vector128.Shuffle(value, predicate.Shuffle);
        }

        var holds = Vector128.OnesComplement(Vector128.Equals(value, Vector128<float>.Zero));
        return predicate.Modifier == ShaderSourceModifier.Not ? Vector128.OnesComplement(holds) : holds;
    }

    /// <summary>Reads the first component of a predicate operand as a truth value.</summary>
    /// <param name="predicate">The predicate operand.</param>
    /// <returns>Whether the predicate holds.</returns>
    private bool IsPredicateTrue(in ShaderOperand predicate) => (Vector128.ExtractMostSignificantBits(GetPredicateMask(in predicate)) & 1) != 0;

    /// <summary>Reads a boolean constant or the first component of the predicate as a truth value.</summary>
    /// <param name="operand">The boolean constant or predicate operand.</param>
    /// <returns>Whether it is true.</returns>
    private bool IsTrue(in ShaderOperand operand) => operand.Type == ShaderRegisterType.Predicate ? IsPredicateTrue(in operand) : _bools[operand.Index];

    /// <summary>Writes a result to the destination register through the destination modifiers and write mask.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="result">The result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Write(in ShaderInstruction instruction, Vector4 result)
    {
        var modifiers = instruction.Modifiers;
        if (modifiers.Shift != 0)
        {
            result *= MathF.ScaleB(1F, modifiers.Shift);
        }

        if (modifiers.Saturate)
        {
            result = Vector4.Clamp(result, Vector4.Zero, Vector4.One);
        }

        ref readonly var destination = ref instruction.Destination;
        if (destination.Components == ShaderTokens.FullWriteMask && !instruction.IsPredicated)
        {
            _file[destination.Slot] = result;
            return;
        }

        var selector = MaskSelectors[destination.Components].AsVector128();
        if (instruction.IsPredicated)
        {
            selector &= GetPredicateMask(instruction.Predicate);
        }

        _file[destination.Slot] = Vector128.ConditionalSelect(selector, result.AsVector128(), _file[destination.Slot].AsVector128()).AsVector4();
    }
}
