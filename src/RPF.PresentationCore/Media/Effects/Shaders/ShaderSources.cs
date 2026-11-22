// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Shaders;

/// <summary>Holds up to four source operands of a shader instruction.</summary>
internal readonly record struct ShaderSources
{
    /// <summary>The index of the third operand.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The first operand.</summary>
    private readonly ShaderOperand _first;

    /// <summary>The second operand.</summary>
    private readonly ShaderOperand _second;

    /// <summary>The third operand.</summary>
    private readonly ShaderOperand _third;

    /// <summary>The fourth operand.</summary>
    private readonly ShaderOperand _fourth;

    /// <summary>Initializes a new instance of the <see cref="ShaderSources"/> struct.</summary>
    /// <param name="count">The number of operands that are present.</param>
    /// <param name="first">The first operand.</param>
    /// <param name="second">The second operand.</param>
    /// <param name="third">The third operand.</param>
    /// <param name="fourth">The fourth operand.</param>
    internal ShaderSources(int count, ShaderOperand first, ShaderOperand second, ShaderOperand third, ShaderOperand fourth)
    {
        Count = count;
        _first = first;
        _second = second;
        _third = third;
        _fourth = fourth;
    }

    /// <summary>Gets the number of operands that are present.</summary>
    internal int Count { get; }

    /// <summary>Gets the first operand.</summary>
    [UnscopedRef]
    internal ref readonly ShaderOperand First => ref _first;

    /// <summary>Gets the second operand.</summary>
    [UnscopedRef]
    internal ref readonly ShaderOperand Second => ref _second;

    /// <summary>Gets the third operand.</summary>
    [UnscopedRef]
    internal ref readonly ShaderOperand Third => ref _third;

    /// <summary>Gets the fourth operand.</summary>
    [UnscopedRef]
    internal ref readonly ShaderOperand Fourth => ref _fourth;

    /// <summary>Gets an operand by position.</summary>
    /// <param name="index">The position, from zero.</param>
    /// <returns>The operand.</returns>
    internal ShaderOperand Get(int index) => index switch
    {
        0 => _first,
        1 => _second,
        ThirdIndex => _third,
        _ => _fourth,
    };
}
