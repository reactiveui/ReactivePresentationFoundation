// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Intrinsics;

namespace RPF.Presentation.Shaders;

/// <summary>Describes one decoded register operand of a shader instruction.</summary>
internal readonly record struct ShaderOperand
{
    /// <summary>Initializes a new instance of the <see cref="ShaderOperand"/> struct.</summary>
    /// <param name="type">The register type.</param>
    /// <param name="index">The register number.</param>
    /// <param name="components">The packed source swizzle, or the destination write mask.</param>
    /// <param name="modifier">The source modifier.</param>
    /// <param name="isRelative">Whether the loop counter is added to the register number.</param>
    internal ShaderOperand(ShaderRegisterType type, int index, byte components, ShaderSourceModifier modifier, bool isRelative)
    {
        Type = type;
        Index = index;
        Slot = ShaderRegisterFile.GetSlot(type, index);
        Components = components;
        Modifier = modifier;
        IsRelative = isRelative;
        Shuffle = CreateShuffle(components);
    }

    /// <summary>Gets the register type.</summary>
    internal ShaderRegisterType Type { get; }

    /// <summary>Gets the register number.</summary>
    internal int Index { get; }

    /// <summary>Gets the slot in the float register file, or the value of <see cref="ShaderRegisterFile.NoSlot"/>.</summary>
    internal int Slot { get; }

    /// <summary>Gets the packed source swizzle, or the destination write mask.</summary>
    internal byte Components { get; }

    /// <summary>Gets the source modifier.</summary>
    internal ShaderSourceModifier Modifier { get; }

    /// <summary>Gets a value indicating whether the loop counter is added to the register number.</summary>
    internal bool IsRelative { get; }

    /// <summary>Gets the component indices that apply the swizzle with a single shuffle.</summary>
    internal Vector128<int> Shuffle { get; }

    /// <summary>Creates the shuffle indices of a packed swizzle.</summary>
    /// <param name="swizzle">The packed swizzle.</param>
    /// <returns>The indices of the source component for each component of the result.</returns>
    private static Vector128<int> CreateShuffle(byte swizzle) => Vector128.Create(
        swizzle & ShaderTokens.SwizzleComponentMask,
        (swizzle >> ShaderTokens.SwizzleSecondShift) & ShaderTokens.SwizzleComponentMask,
        (swizzle >> ShaderTokens.SwizzleThirdShift) & ShaderTokens.SwizzleComponentMask,
        (swizzle >> ShaderTokens.SwizzleFourthShift) & ShaderTokens.SwizzleComponentMask);
}
