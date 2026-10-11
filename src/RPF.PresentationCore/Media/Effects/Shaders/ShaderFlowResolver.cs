// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Removes declarations from a shader and resolves the jump targets of its flow control.</summary>
internal sealed class ShaderFlowResolver
{
    /// <summary>The deepest nesting of loops and repeat blocks that Direct3D 9 allows.</summary>
    private const int MaximumLoopDepth = 4;

    /// <summary>The executable instructions.</summary>
    private readonly List<ShaderInstruction> _code = [];

    /// <summary>The open conditional, loop and repeat blocks.</summary>
    private readonly List<Block> _blocks = [];

    /// <summary>The code index of each label number.</summary>
    private readonly Dictionary<int, int> _labels = [];

    /// <summary>The code indices of the calls that still need their label resolved.</summary>
    private readonly List<int> _calls = [];

    /// <summary>The number of open loop and repeat blocks.</summary>
    private int _loopDepth;

    /// <summary>Prevents a default instance of the <see cref="ShaderFlowResolver"/> class from being created.</summary>
    private ShaderFlowResolver()
    {
    }

    /// <summary>Builds the executable instructions of a shader.</summary>
    /// <param name="statements">Every statement of the shader.</param>
    /// <returns>The executable instructions with resolved jump targets.</returns>
    internal static ShaderInstruction[] Resolve(ShaderInstruction[] statements)
    {
        var resolver = new ShaderFlowResolver();
        foreach (var statement in statements)
        {
            if (statement.Opcode is not (ShaderOpcode.Dcl or ShaderOpcode.Def or ShaderOpcode.Defi or ShaderOpcode.Defb))
            {
                resolver.Add(in statement);
            }
        }

        return resolver.Finish();
    }

    /// <summary>Appends an instruction and updates the block bookkeeping.</summary>
    /// <param name="instruction">The instruction.</param>
    private void Add(in ShaderInstruction instruction)
    {
        var index = _code.Count;
        _code.Add(instruction);
        var opcode = instruction.Opcode;
        if (opcode is ShaderOpcode.If or ShaderOpcode.Ifc)
        {
            _blocks.Add(new(opcode, index));
        }
        else if (opcode is ShaderOpcode.Rep or ShaderOpcode.Loop)
        {
            OpenLoop(opcode, index);
        }
        else if (opcode == ShaderOpcode.Else)
        {
            AddElse(index);
        }
        else if (opcode == ShaderOpcode.Endif)
        {
            CloseConditional(index);
        }
        else if (opcode is ShaderOpcode.Endrep or ShaderOpcode.Endloop)
        {
            CloseLoop(opcode, index);
        }
        else
        {
            AddOther(opcode, index);
        }
    }

    /// <summary>Handles the opcodes that do not open or close a block.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="index">The code index.</param>
    private void AddOther(ShaderOpcode opcode, int index)
    {
        if (opcode is ShaderOpcode.Break or ShaderOpcode.Breakc or ShaderOpcode.Breakp)
        {
            FindLoop().Breaks.Add(index);
        }
        else if (opcode is ShaderOpcode.Call or ShaderOpcode.Callnz)
        {
            _calls.Add(index);
        }
        else if (opcode == ShaderOpcode.Label)
        {
            AddLabel(index);
        }
    }

    /// <summary>Records a label.</summary>
    /// <param name="index">The code index of the label.</param>
    private void AddLabel(int index)
    {
        ShaderBytecodeReader.Require(_labels.TryAdd(_code[index].Sources.First.Index, index), "A pixel shader label is defined twice.");
    }

    /// <summary>Opens a loop or repeat block.</summary>
    /// <param name="opcode">The opening opcode.</param>
    /// <param name="index">The code index.</param>
    private void OpenLoop(ShaderOpcode opcode, int index)
    {
        _loopDepth++;
        if (_loopDepth > MaximumLoopDepth)
        {
            throw ShaderBytecodeReader.Invalid("The pixel shader nests loops too deeply.");
        }

        _blocks.Add(new(opcode, index));
    }

    /// <summary>Handles an else.</summary>
    /// <param name="index">The code index.</param>
    private void AddElse(int index)
    {
        if (_blocks.Count == 0 || _blocks[^1].Opcode is not (ShaderOpcode.If or ShaderOpcode.Ifc) || _blocks[^1].ElseIndex >= 0)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader else has no matching if.");
        }

        _blocks[^1].ElseIndex = index;
    }

    /// <summary>Closes a conditional block.</summary>
    /// <param name="index">The code index of the endif.</param>
    private void CloseConditional(int index)
    {
        if (_blocks.Count == 0 || _blocks[^1].Opcode is not (ShaderOpcode.If or ShaderOpcode.Ifc))
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader endif has no matching if.");
        }

        var block = _blocks[^1];
        _blocks.RemoveAt(_blocks.Count - 1);
        if (block.ElseIndex >= 0)
        {
            _code[block.Start] = _code[block.Start].WithTarget(block.ElseIndex);
            _code[block.ElseIndex] = _code[block.ElseIndex].WithTarget(index);
        }
        else
        {
            _code[block.Start] = _code[block.Start].WithTarget(index);
        }
    }

    /// <summary>Closes a loop or repeat block.</summary>
    /// <param name="opcode">The closing opcode.</param>
    /// <param name="index">The code index of the closing instruction.</param>
    private void CloseLoop(ShaderOpcode opcode, int index)
    {
        var expected = opcode == ShaderOpcode.Endrep ? ShaderOpcode.Rep : ShaderOpcode.Loop;
        if (_blocks.Count == 0 || _blocks[^1].Opcode != expected)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader loop end has no matching loop.");
        }

        var block = _blocks[^1];
        _blocks.RemoveAt(_blocks.Count - 1);
        _loopDepth--;
        _code[block.Start] = _code[block.Start].WithTarget(index);
        _code[index] = _code[index].WithTarget(block.Start);
        foreach (var breakIndex in block.Breaks)
        {
            _code[breakIndex] = _code[breakIndex].WithTarget(index);
        }
    }

    /// <summary>Finds the innermost open loop block.</summary>
    /// <returns>The block.</returns>
    private Block FindLoop()
    {
        for (var i = _blocks.Count - 1; i >= 0; i--)
        {
            if (_blocks[i].Opcode is ShaderOpcode.Rep or ShaderOpcode.Loop)
            {
                return _blocks[i];
            }
        }

        throw ShaderBytecodeReader.Invalid("A pixel shader break is not inside a loop.");
    }

    /// <summary>Checks that every block is closed and resolves the calls.</summary>
    /// <returns>The executable instructions.</returns>
    private ShaderInstruction[] Finish()
    {
        if (_blocks.Count != 0)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader block is not closed.");
        }

        foreach (var call in _calls)
        {
            if (!_labels.TryGetValue(_code[call].Sources.First.Index, out var target))
            {
                throw ShaderBytecodeReader.Invalid("A pixel shader calls a label that is not defined.");
            }

            _code[call] = _code[call].WithTarget(target);
        }

        return _code.ToArray();
    }

    /// <summary>Tracks one open block.</summary>
    private sealed class Block
    {
        /// <summary>Initializes a new instance of the <see cref="Block"/> class.</summary>
        /// <param name="opcode">The opening opcode.</param>
        /// <param name="start">The code index of the opening instruction.</param>
        internal Block(ShaderOpcode opcode, int start)
        {
            Opcode = opcode;
            Start = start;
        }

        /// <summary>Gets the opening opcode.</summary>
        internal ShaderOpcode Opcode { get; }

        /// <summary>Gets the code index of the opening instruction.</summary>
        internal int Start { get; }

        /// <summary>Gets or sets the code index of the else, or minus one.</summary>
        internal int ElseIndex { get; set; } = -1;

        /// <summary>Gets the code indices of the breaks inside the block.</summary>
        internal List<int> Breaks { get; } = [];
    }
}
