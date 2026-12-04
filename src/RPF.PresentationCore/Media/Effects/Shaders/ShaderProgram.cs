// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>Holds a validated, precompiled pixel shader that the interpreter can run for many pixels.</summary>
internal sealed class ShaderProgram
{
    /// <summary>The usage value of an input register that no declaration describes.</summary>
    internal const int UnknownUsage = -1;

    /// <summary>The declaration usage that marks a texture coordinate.</summary>
    internal const int TexCoordUsage = 5;

    /// <summary>Initializes a new instance of the <see cref="ShaderProgram"/> class.</summary>
    /// <param name="major">The major shader model version.</param>
    /// <param name="minor">The minor shader model version.</param>
    /// <param name="statements">Every instruction in file order, including declarations and definitions.</param>
    /// <param name="code">The executable instructions with resolved jump targets.</param>
    internal ShaderProgram(int major, int minor, ShaderInstruction[] statements, ShaderInstruction[] code)
    {
        Major = major;
        Minor = minor;
        Statements = statements;
        Code = code;
        FloatDefaults = new Vector4[ShaderRegisterFile.ConstCount];
        FloatDefined = new bool[ShaderRegisterFile.ConstCount];
        IntDefaults = new Vector4[ShaderRegisterFile.IntCount];
        IntDefined = new bool[ShaderRegisterFile.IntCount];
        BoolDefaults = new bool[ShaderRegisterFile.BoolCount];
        BoolDefined = new bool[ShaderRegisterFile.BoolCount];
        InputUsages = new int[ShaderRegisterFile.InputCount];
        InputUsageIndices = new int[ShaderRegisterFile.InputCount];
        Array.Fill(InputUsages, UnknownUsage);
        foreach (var statement in statements)
        {
            Collect(in statement);
        }
    }

    /// <summary>Gets the major shader model version.</summary>
    internal int Major { get; }

    /// <summary>Gets the minor shader model version.</summary>
    internal int Minor { get; }

    /// <summary>Gets every instruction in file order, including declarations and definitions.</summary>
    internal ShaderInstruction[] Statements { get; }

    /// <summary>Gets the executable instructions with resolved jump targets.</summary>
    internal ShaderInstruction[] Code { get; }

    /// <summary>Gets the float constants the shader defines.</summary>
    internal Vector4[] FloatDefaults { get; }

    /// <summary>Gets which float constants the shader defines.</summary>
    internal bool[] FloatDefined { get; }

    /// <summary>Gets the integer constants the shader defines.</summary>
    internal Vector4[] IntDefaults { get; }

    /// <summary>Gets which integer constants the shader defines.</summary>
    internal bool[] IntDefined { get; }

    /// <summary>Gets the boolean constants the shader defines.</summary>
    internal bool[] BoolDefaults { get; }

    /// <summary>Gets which boolean constants the shader defines.</summary>
    internal bool[] BoolDefined { get; }

    /// <summary>Gets the declared usage of each input register, or <see cref="UnknownUsage"/>.</summary>
    internal int[] InputUsages { get; }

    /// <summary>Gets the declared usage index of each input register.</summary>
    internal int[] InputUsageIndices { get; }

    /// <summary>Gets a value indicating whether the shader reads derivatives with dsx or dsy, which run over two by two quads of pixels.</summary>
    internal bool UsesDerivatives { get; private set; }

    /// <summary>Gets a bit set of the sampler registers the shader reads.</summary>
    internal int UsedSamplers { get; private set; }

    /// <summary>Gets the highest float constant register the shader reads, plus one.</summary>
    internal int ConstantRegisterCount { get; private set; }

    /// <summary>Records what a statement defines or declares.</summary>
    /// <param name="statement">The statement.</param>
    private void Collect(in ShaderInstruction statement)
    {
        var index = statement.Destination.Index;
        var opcode = statement.Opcode;
        UsesDerivatives |= opcode is ShaderOpcode.Dsx or ShaderOpcode.Dsy;
        if (opcode == ShaderOpcode.Def)
        {
            FloatDefaults[index] = statement.Immediate;
            FloatDefined[index] = true;
        }
        else if (opcode == ShaderOpcode.Defi)
        {
            IntDefaults[index] = statement.Immediate;
            IntDefined[index] = true;
        }
        else if (opcode == ShaderOpcode.Defb)
        {
            BoolDefaults[index] = statement.Immediate.X != 0;
            BoolDefined[index] = true;
        }
        else if (opcode == ShaderOpcode.Dcl)
        {
            CollectDeclaration(in statement);
        }
        else
        {
            CollectUses(in statement);
        }
    }

    /// <summary>Records the usage that a declaration gives an input register.</summary>
    /// <param name="statement">The declaration.</param>
    private void CollectDeclaration(in ShaderInstruction statement)
    {
        if (statement.Destination.Type != ShaderRegisterType.Input)
        {
            return;
        }

        InputUsages[statement.Destination.Index] = (int)statement.Immediate.X;
        InputUsageIndices[statement.Destination.Index] = (int)statement.Immediate.Y;
    }

    /// <summary>Records the sampler and constant registers that an executable instruction reads.</summary>
    /// <param name="statement">The instruction.</param>
    private void CollectUses(in ShaderInstruction statement)
    {
        for (var i = 0; i < statement.Sources.Count; i++)
        {
            var operand = statement.Sources.Get(i);
            if (operand.Type == ShaderRegisterType.Sampler)
            {
                UsedSamplers |= 1 << operand.Index;
            }
            else if (operand.Type == ShaderRegisterType.Const)
            {
                ConstantRegisterCount = Math.Max(ConstantRegisterCount, operand.Index + 1);
            }
        }
    }
}
