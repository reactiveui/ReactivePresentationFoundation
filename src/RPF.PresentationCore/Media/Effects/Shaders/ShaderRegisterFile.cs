// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Describes the flat layout of the float registers that the shader virtual machine reads and writes.</summary>
internal static class ShaderRegisterFile
{
    /// <summary>The slot of the first temporary register.</summary>
    internal const int TempBase = 0;

    /// <summary>The number of temporary registers.</summary>
    internal const int TempCount = 32;

    /// <summary>The slot of the first input register.</summary>
    internal const int InputBase = 32;

    /// <summary>The number of input registers.</summary>
    internal const int InputCount = 16;

    /// <summary>The slot of the first texture coordinate register.</summary>
    internal const int TextureBase = 48;

    /// <summary>The number of texture coordinate registers.</summary>
    internal const int TextureCount = 8;

    /// <summary>The slot of the first colour output register.</summary>
    internal const int ColorOutBase = 56;

    /// <summary>The number of colour output registers.</summary>
    internal const int ColorOutCount = 4;

    /// <summary>The slot of the depth output register.</summary>
    internal const int DepthSlot = 60;

    /// <summary>The slot of the first miscellaneous register, vPos.</summary>
    internal const int MiscBase = 61;

    /// <summary>The slot of the first float constant register.</summary>
    internal const int ConstBase = 64;

    /// <summary>The number of float constant registers a shader can address.</summary>
    internal const int ConstCount = 224;

    /// <summary>The slot of the predicate register, p0, which holds one for a true component and zero for a false one.</summary>
    internal const int PredicateSlot = ConstBase + ConstCount;

    /// <summary>The total number of slots.</summary>
    internal const int Size = PredicateSlot + 1;

    /// <summary>The slot of a register that does not live in the float register file.</summary>
    internal const int NoSlot = -1;

    /// <summary>The number of integer constant registers.</summary>
    internal const int IntCount = 16;

    /// <summary>The number of boolean constant registers.</summary>
    internal const int BoolCount = 16;

    /// <summary>The number of sampler registers.</summary>
    internal const int SamplerCount = 16;

    /// <summary>The number of float constant registers of a shader model two shader.</summary>
    internal const int ModelTwoConstCount = 32;

    /// <summary>The number of input registers of a shader model two shader.</summary>
    internal const int ModelTwoInputCount = 2;

    /// <summary>The number of input registers of a shader model three shader.</summary>
    internal const int ModelThreeInputCount = 10;

    /// <summary>The number of labels a shader can define.</summary>
    internal const int LabelCount = 2048;

    /// <summary>The number of miscellaneous registers, vPos and vFace.</summary>
    internal const int MiscCount = 2;

    /// <summary>Gets the slot of a register in the float register file.</summary>
    /// <param name="type">The register type.</param>
    /// <param name="index">The register number.</param>
    /// <returns>The slot, or <see cref="NoSlot"/> when the register does not live in the float register file.</returns>
    internal static int GetSlot(ShaderRegisterType type, int index) => type switch
    {
        ShaderRegisterType.Temp => TempBase + index,
        ShaderRegisterType.Input => InputBase + index,
        ShaderRegisterType.Texture => TextureBase + index,
        ShaderRegisterType.ColorOut => ColorOutBase + index,
        ShaderRegisterType.DepthOut => DepthSlot,
        ShaderRegisterType.MiscType => MiscBase + index,
        ShaderRegisterType.Const => ConstBase + index,
        ShaderRegisterType.Predicate => PredicateSlot,
        _ => NoSlot,
    };

    /// <summary>Gets the number of registers of a type that a shader model allows.</summary>
    /// <param name="type">The register type.</param>
    /// <param name="major">The major shader model version.</param>
    /// <returns>The number of registers.</returns>
    internal static int GetLimit(ShaderRegisterType type, int major)
    {
        var modelThree = major >= ShaderTokens.ShaderModelThree;
        return type switch
        {
            ShaderRegisterType.Temp => TempCount,
            ShaderRegisterType.Input => modelThree ? ModelThreeInputCount : ModelTwoInputCount,
            ShaderRegisterType.Texture => modelThree ? 0 : TextureCount,
            ShaderRegisterType.Const => modelThree ? ConstCount : ModelTwoConstCount,
            ShaderRegisterType.ConstInt => IntCount,
            ShaderRegisterType.ColorOut => modelThree ? ColorOutCount : 1,
            ShaderRegisterType.DepthOut or ShaderRegisterType.Loop or ShaderRegisterType.Predicate => 1,
            ShaderRegisterType.Sampler => SamplerCount,
            ShaderRegisterType.ConstBool => BoolCount,
            ShaderRegisterType.MiscType => modelThree ? MiscCount : 0,
            ShaderRegisterType.Label => LabelCount,
            _ => 0,
        };
    }
}
