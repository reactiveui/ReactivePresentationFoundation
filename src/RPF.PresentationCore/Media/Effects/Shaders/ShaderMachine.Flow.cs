// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The flow control instructions of the shader machine.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>The comparison code of greater than.</summary>
    private const byte CompareGreater = 1;

    /// <summary>The comparison code of equal.</summary>
    private const byte CompareEqual = 2;

    /// <summary>The comparison code of greater than or equal.</summary>
    private const byte CompareGreaterEqual = 3;

    /// <summary>The comparison code of less than.</summary>
    private const byte CompareLess = 4;

    /// <summary>The comparison code of not equal.</summary>
    private const byte CompareNotEqual = 5;

    /// <summary>The number that a pc takes when the shader ends.</summary>
    private const int EndOfShader = -1;

    /// <summary>Executes a conditional, loop or call instruction.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction, or a negative number when the shader has ended.</returns>
    private int ExecuteFlow(in ShaderInstruction instruction, int pc) => instruction.Family switch
    {
        ShaderOpFamily.Branch => ExecuteBranch(in instruction, pc),
        ShaderOpFamily.Loop => ExecuteLoop(in instruction, pc),
        _ => ExecuteCall(in instruction, pc),
    };

    /// <summary>Executes if, if with a comparison, else and endif.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction.</returns>
    private int ExecuteBranch(in ShaderInstruction instruction, int pc) => instruction.Opcode switch
    {
        ShaderOpcode.If => _bools[instruction.Sources.First.Index] ? pc + 1 : instruction.Target + 1,
        ShaderOpcode.Ifc => Compare(in instruction) ? pc + 1 : instruction.Target + 1,
        ShaderOpcode.Else => instruction.Target + 1,
        _ => pc + 1,
    };

    /// <summary>Compares the first components of the two sources of an instruction.</summary>
    /// <param name="instruction">The instruction, whose control selects the comparison.</param>
    /// <returns>Whether the comparison holds.</returns>
    private bool Compare(in ShaderInstruction instruction)
    {
        var a = Fetch(instruction.Sources.First).X;
        var b = Fetch(instruction.Sources.Second).X;
        return instruction.Control switch
        {
            CompareGreater => a > b,
            CompareEqual => MathF.Abs(a - b) <= float.Epsilon,
            CompareGreaterEqual => a >= b,
            CompareLess => a < b,
            CompareNotEqual => MathF.Abs(a - b) > float.Epsilon,
            _ => a <= b,
        };
    }

    /// <summary>Executes rep, loop, endrep, endloop, break and break with a comparison.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction.</returns>
    private int ExecuteLoop(in ShaderInstruction instruction, int pc) => instruction.Opcode switch
    {
        ShaderOpcode.Rep => BeginLoop(in instruction, pc, 0, 0),
        ShaderOpcode.Loop => BeginCountedLoop(in instruction, pc),
        ShaderOpcode.Endrep or ShaderOpcode.Endloop => EndIteration(in instruction, pc),
        ShaderOpcode.Break => LeaveLoop(in instruction),
        _ => Compare(in instruction) ? LeaveLoop(in instruction) : pc + 1,
    };

    /// <summary>Starts a loop that has a loop counter.</summary>
    /// <param name="instruction">The loop instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction.</returns>
    private int BeginCountedLoop(in ShaderInstruction instruction, int pc)
    {
        var counter = _ints[instruction.Sources.Second.Index];
        return BeginLoop(in instruction, pc, (int)counter.Y, (int)counter.Z);
    }

    /// <summary>Starts a loop or repeat block.</summary>
    /// <param name="instruction">The rep or loop instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <param name="start">The first value of the loop counter.</param>
    /// <param name="step">The value the loop counter grows by.</param>
    /// <returns>The index of the next instruction.</returns>
    private int BeginLoop(in ShaderInstruction instruction, int pc, int start, int step)
    {
        var register = instruction.Opcode == ShaderOpcode.Rep ? instruction.Sources.First.Index : instruction.Sources.Second.Index;
        var count = (int)_ints[register].X;
        if (count <= 0 || _loopDepth >= MaximumLoopDepth)
        {
            return instruction.Target + 1;
        }

        _loopStarts[_loopDepth] = pc + 1;
        _loopRemaining[_loopDepth] = count;
        _loopSteps[_loopDepth] = step;
        _loopOuterCounters[_loopDepth] = _loopCounter;
        _loopDepth++;
        _loopCounter = instruction.Opcode == ShaderOpcode.Loop ? start : _loopCounter;
        return pc + 1;
    }

    /// <summary>Ends one iteration of a loop or repeat block.</summary>
    /// <param name="instruction">The endrep or endloop instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction.</returns>
    private int EndIteration(in ShaderInstruction instruction, int pc)
    {
        if (_loopDepth == 0)
        {
            return pc + 1;
        }

        var top = _loopDepth - 1;
        _loopRemaining[top]--;
        _loopCounter += instruction.Opcode == ShaderOpcode.Endloop ? _loopSteps[top] : 0;
        if (_loopRemaining[top] > 0)
        {
            return _loopStarts[top];
        }

        _loopCounter = _loopOuterCounters[top];
        _loopDepth--;
        return pc + 1;
    }

    /// <summary>Leaves the innermost loop.</summary>
    /// <param name="instruction">The break instruction, whose target is the end of the loop.</param>
    /// <returns>The index after the end of the loop.</returns>
    private int LeaveLoop(in ShaderInstruction instruction)
    {
        if (_loopDepth > 0)
        {
            _loopDepth--;
            _loopCounter = _loopOuterCounters[_loopDepth];
        }

        return instruction.Target + 1;
    }

    /// <summary>Executes call, callnz and ret.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="pc">The index of the instruction.</param>
    /// <returns>The index of the next instruction, or a negative number when the shader has ended.</returns>
    private int ExecuteCall(in ShaderInstruction instruction, int pc) => instruction.Opcode switch
    {
        ShaderOpcode.Call => Enter(instruction.Target, pc),
        ShaderOpcode.Callnz => _bools[instruction.Sources.Second.Index] ? Enter(instruction.Target, pc) : pc + 1,
        _ => LeaveSubroutine(),
    };

    /// <summary>Returns from a subroutine.</summary>
    /// <returns>The index of the instruction after the call, or a negative number when the shader has ended.</returns>
    private int LeaveSubroutine()
    {
        if (_callDepth == 0)
        {
            return EndOfShader;
        }

        _callDepth--;
        return _callStack[_callDepth];
    }

    /// <summary>Calls a subroutine.</summary>
    /// <param name="label">The index of the label instruction.</param>
    /// <param name="pc">The index of the call instruction.</param>
    /// <returns>The index of the first instruction of the subroutine, or a negative number when calls are nested too deeply.</returns>
    private int Enter(int label, int pc)
    {
        if (_callDepth >= MaximumCallDepth)
        {
            return EndOfShader;
        }

        _callStack[_callDepth] = pc + 1;
        _callDepth++;
        return label + 1;
    }
}
