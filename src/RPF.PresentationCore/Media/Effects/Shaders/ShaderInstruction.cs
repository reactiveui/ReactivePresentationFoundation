// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>Holds one decoded shader instruction in the form the interpreter executes.</summary>
internal readonly record struct ShaderInstruction
{
    /// <summary>The destination operand.</summary>
    private readonly ShaderOperand _destination;

    /// <summary>The source operands.</summary>
    private readonly ShaderSources _sources;

    /// <summary>Initializes a new instance of the <see cref="ShaderInstruction"/> struct.</summary>
    /// <param name="opcode">The operation.</param>
    /// <param name="control">The comparison or texture load control.</param>
    /// <param name="destination">The destination operand.</param>
    /// <param name="modifiers">The destination modifiers.</param>
    /// <param name="sources">The source operands.</param>
    internal ShaderInstruction(ShaderOpcode opcode, byte control, ShaderOperand destination, ShaderDestinationModifiers modifiers, in ShaderSources sources)
    {
        Opcode = opcode;
        Family = ShaderOpcodeInfo.GetFamily(opcode);
        Control = control;
        _destination = destination;
        Modifiers = modifiers;
        _sources = sources;
    }

    /// <summary>Gets the operation.</summary>
    internal ShaderOpcode Opcode { get; }

    /// <summary>Gets the interpreter family of the operation.</summary>
    internal ShaderOpFamily Family { get; }

    /// <summary>Gets the comparison of a conditional instruction, or the project and bias bits of a texture load.</summary>
    internal byte Control { get; }

    /// <summary>Gets the destination operand.</summary>
    [UnscopedRef]
    internal ref readonly ShaderOperand Destination => ref _destination;

    /// <summary>Gets the destination modifiers.</summary>
    internal ShaderDestinationModifiers Modifiers { get; }

    /// <summary>Gets the source operands.</summary>
    [UnscopedRef]
    internal ref readonly ShaderSources Sources => ref _sources;

    /// <summary>Gets a value indicating whether the instruction runs only for the components that the predicate holds for.</summary>
    internal bool IsPredicated { get; init; }

    /// <summary>Gets the predicate operand of a predicated instruction.</summary>
    internal ShaderOperand Predicate { get; init; }

    /// <summary>Gets the immediate value of a constant definition, or the declaration usage and index of a declaration.</summary>
    internal Vector4 Immediate { get; init; }

    /// <summary>Gets the instruction index that flow control jumps to, or the label number of a call.</summary>
    internal int Target { get; init; }

    /// <summary>Returns a copy with another jump target.</summary>
    /// <param name="target">The jump target.</param>
    /// <returns>The copy.</returns>
    internal ShaderInstruction WithTarget(int target) => this with { Target = target };
}
