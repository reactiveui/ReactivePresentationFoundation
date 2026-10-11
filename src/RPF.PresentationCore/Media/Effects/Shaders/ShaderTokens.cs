// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The bit layout of Direct3D 9 shader tokens.</summary>
internal static class ShaderTokens
{
    /// <summary>The mask of the shader type marker in a version token.</summary>
    internal const uint VersionTypeMask = 0xFFFF0000;

    /// <summary>The pixel shader marker in a version token.</summary>
    internal const uint PixelShaderMarker = 0xFFFF0000;

    /// <summary>The end token.</summary>
    internal const uint End = 0x0000FFFF;

    /// <summary>The opcode of a comment token.</summary>
    internal const uint CommentOpcode = 0xFFFE;

    /// <summary>The opcode of a phase token.</summary>
    internal const uint PhaseOpcode = 0xFFFD;

    /// <summary>The mask of the opcode in an instruction token.</summary>
    internal const uint OpcodeMask = 0x0000FFFF;

    /// <summary>The shift of the instruction specific control bits.</summary>
    internal const int ControlShift = 16;

    /// <summary>The mask of the instruction specific control bits after shifting.</summary>
    internal const uint ControlMask = 0xFF;

    /// <summary>The shift of the instruction length.</summary>
    internal const int LengthShift = 24;

    /// <summary>The mask of the instruction length after shifting.</summary>
    internal const uint LengthMask = 0xF;

    /// <summary>The shift of the comment length.</summary>
    internal const int CommentLengthShift = 16;

    /// <summary>The mask of the comment length after shifting.</summary>
    internal const uint CommentLengthMask = 0x7FFF;

    /// <summary>The predication flag of an instruction token.</summary>
    internal const uint PredicatedFlag = 0x10000000;

    /// <summary>The bit that every parameter token has set.</summary>
    internal const uint ParameterMarker = 0x80000000;

    /// <summary>The mask of the register number.</summary>
    internal const uint RegisterNumberMask = 0x000007FF;

    /// <summary>The shift of the low register type bits.</summary>
    internal const int RegisterTypeShift = 28;

    /// <summary>The mask of the low register type bits after shifting.</summary>
    internal const uint RegisterTypeMask = 0x7;

    /// <summary>The shift of the high register type bits.</summary>
    internal const int RegisterTypeHighShift = 8;

    /// <summary>The mask of the high register type bits before shifting.</summary>
    internal const uint RegisterTypeHighMask = 0x1800;

    /// <summary>The relative addressing flag of a parameter token.</summary>
    internal const uint RelativeFlag = 0x2000;

    /// <summary>The shift of the destination write mask.</summary>
    internal const int WriteMaskShift = 16;

    /// <summary>The mask of the destination write mask after shifting.</summary>
    internal const uint WriteMaskMask = 0xF;

    /// <summary>The write mask that selects every component.</summary>
    internal const byte FullWriteMask = 0xF;

    /// <summary>The shift of the destination modifiers.</summary>
    internal const int DestinationModifierShift = 20;

    /// <summary>The mask of the destination modifiers after shifting.</summary>
    internal const uint DestinationModifierMask = 0xF;

    /// <summary>The saturate destination modifier after shifting.</summary>
    internal const uint SaturateFlag = 0x1;

    /// <summary>The partial precision destination modifier after shifting.</summary>
    internal const uint PartialPrecisionFlag = 0x2;

    /// <summary>The centroid destination modifier after shifting.</summary>
    internal const uint CentroidFlag = 0x4;

    /// <summary>The shift of the destination result shift.</summary>
    internal const int ResultShiftShift = 24;

    /// <summary>The mask of the destination result shift after shifting.</summary>
    internal const uint ResultShiftMask = 0xF;

    /// <summary>The sign bit of the four bit result shift.</summary>
    internal const int ResultShiftSign = 0x8;

    /// <summary>The range of the four bit result shift.</summary>
    internal const int ResultShiftRange = 0x10;

    /// <summary>The shift of the source swizzle.</summary>
    internal const int SwizzleShift = 16;

    /// <summary>The mask of the source swizzle after shifting.</summary>
    internal const uint SwizzleMask = 0xFF;

    /// <summary>The number of bits that select one swizzle component.</summary>
    internal const int SwizzleComponentBits = 2;

    /// <summary>The shift of the second swizzle component.</summary>
    internal const int SwizzleSecondShift = 2;

    /// <summary>The shift of the third swizzle component.</summary>
    internal const int SwizzleThirdShift = 4;

    /// <summary>The shift of the fourth swizzle component.</summary>
    internal const int SwizzleFourthShift = 6;

    /// <summary>The mask of one swizzle component.</summary>
    internal const int SwizzleComponentMask = 3;

    /// <summary>The identity swizzle, xyzw.</summary>
    internal const byte IdentitySwizzle = 0xE4;

    /// <summary>The shift of the source modifier.</summary>
    internal const int SourceModifierShift = 24;

    /// <summary>The mask of the source modifier after shifting.</summary>
    internal const uint SourceModifierMask = 0xF;

    /// <summary>The shift of the declaration usage index.</summary>
    internal const int UsageIndexShift = 16;

    /// <summary>The mask of the declaration usage index after shifting.</summary>
    internal const uint UsageIndexMask = 0xF;

    /// <summary>The mask of the declaration usage.</summary>
    internal const uint UsageMask = 0x1F;

    /// <summary>The shift of the declaration sampler texture type.</summary>
    internal const int SamplerTypeShift = 27;

    /// <summary>The mask of the declaration sampler texture type after shifting.</summary>
    internal const uint SamplerTypeMask = 0xF;

    /// <summary>The number of components of a register.</summary>
    internal const int ComponentCount = 4;

    /// <summary>The number of bytes of a token.</summary>
    internal const int TokenSize = 4;

    /// <summary>The control bit of a texture load that divides the coordinates by their last component.</summary>
    internal const byte ProjectControl = 1;

    /// <summary>The control bit of a texture load that biases the level of detail.</summary>
    internal const byte BiasControl = 2;

    /// <summary>The major version of the first supported shader model.</summary>
    internal const int ShaderModelTwo = 2;

    /// <summary>The major version of the second supported shader model.</summary>
    internal const int ShaderModelThree = 3;

    /// <summary>The shift of the major version in a version token.</summary>
    internal const int MajorVersionShift = 8;

    /// <summary>The mask of one version byte.</summary>
    internal const uint VersionByteMask = 0xFF;
}
