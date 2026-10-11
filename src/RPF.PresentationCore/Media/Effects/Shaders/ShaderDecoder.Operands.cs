// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Decodes and validates the operands of shader instructions.</summary>
internal sealed partial class ShaderDecoder
{
    /// <summary>The greatest comparison code of a conditional instruction.</summary>
    private const byte LastComparison = 6;

    /// <summary>The first result shift that is negative.</summary>
    private const int FirstNegativeShift = 8;

    /// <summary>The destination modifier bits that are defined.</summary>
    private const uint DefinedDestinationModifiers = ShaderTokens.SaturateFlag | ShaderTokens.PartialPrecisionFlag | ShaderTokens.CentroidFlag;

    /// <summary>The control bits that a texture load defines.</summary>
    private const int TextureLoadControls = ShaderTokens.ProjectControl | ShaderTokens.BiasControl;

    /// <summary>The position of the first source that a texture instruction reads as a coordinate.</summary>
    private const int FirstExtraSource = 2;

    /// <summary>Converts a raw constant definition value to the float the register file stores.</summary>
    /// <param name="opcode">The definition opcode.</param>
    /// <param name="raw">The raw token.</param>
    /// <returns>The value.</returns>
    private static float ConvertConstant(ShaderOpcode opcode, uint raw) => opcode switch
    {
        ShaderOpcode.Def => BitConverter.UInt32BitsToSingle(raw),
        ShaderOpcode.Defb => raw == 0 ? 0 : 1,
        _ => (int)raw,
    };

    /// <summary>Checks whether a register type can be read by a float instruction.</summary>
    /// <param name="type">The register type.</param>
    /// <returns>Whether it can.</returns>
    private static bool IsFloatSource(ShaderRegisterType type) =>
        type is ShaderRegisterType.Temp or ShaderRegisterType.Input or ShaderRegisterType.Const or ShaderRegisterType.Texture or ShaderRegisterType.MiscType;

    /// <summary>Checks whether a source modifier is defined.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsKnownModifier(ShaderSourceModifier modifier) =>
        modifier is >= ShaderSourceModifier.None and <= ShaderSourceModifier.Times2Negate or ShaderSourceModifier.Absolute or ShaderSourceModifier.AbsoluteNegate or ShaderSourceModifier.Not;

    /// <summary>Decodes the register type of an operand token.</summary>
    /// <param name="token">The operand token.</param>
    /// <returns>The register type.</returns>
    private static ShaderRegisterType DecodeType(uint token) =>
        (ShaderRegisterType)(((token >> ShaderTokens.RegisterTypeShift) & ShaderTokens.RegisterTypeMask) |
            ((token & ShaderTokens.RegisterTypeHighMask) >> ShaderTokens.RegisterTypeHighShift));

    /// <summary>Checks the register types and controls of an executable instruction.</summary>
    /// <param name="info">The description of the opcode.</param>
    /// <param name="control">The instruction specific control bits.</param>
    /// <param name="destination">The destination operand.</param>
    /// <param name="sources">The source operands.</param>
    private static void ValidateOperation(in ShaderOpcodeInfo info, byte control, ShaderOperand destination, in ShaderSources sources)
    {
        if (info.HasDestination)
        {
            ValidateDestination(info.Opcode, destination);
        }

        ShaderBytecodeReader.Require(AreOperandsValid(in info, control, in sources), $"The operands of the pixel shader instruction {info.Mnemonic} are not valid.");
    }

    /// <summary>Checks the source operands of an instruction.</summary>
    /// <param name="info">The description of the opcode.</param>
    /// <param name="control">The instruction specific control bits.</param>
    /// <param name="sources">The source operands.</param>
    /// <returns>Whether the sources are valid.</returns>
    private static bool AreOperandsValid(in ShaderOpcodeInfo info, byte control, in ShaderSources sources) => info.Family switch
    {
        ShaderOpFamily.Texture => ValidateTexture(info.Opcode, control, in sources),
        ShaderOpFamily.Compare => control is >= 1 and <= LastComparison && AreFloatSources(in sources, 0, sources.Count),
        ShaderOpFamily.None or ShaderOpFamily.Branch or ShaderOpFamily.Loop or ShaderOpFamily.Call => ValidateControlFlow(info.Opcode, control, in sources),
        _ => AreFloatSources(in sources, 0, sources.Count),
    };

    /// <summary>Checks the destination register type of an instruction.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="destination">The destination operand.</param>
    private static void ValidateDestination(ShaderOpcode opcode, ShaderOperand destination)
    {
        var valid = opcode switch
        {
            ShaderOpcode.Texkill => destination.Type is ShaderRegisterType.Temp or ShaderRegisterType.Texture,
            ShaderOpcode.Setp => destination.Type == ShaderRegisterType.Predicate,
            _ => destination.Type is ShaderRegisterType.Temp or ShaderRegisterType.ColorOut or ShaderRegisterType.DepthOut,
        };
        ShaderBytecodeReader.Require(valid, $"The pixel shader instruction {opcode} cannot write to a {destination.Type} register.");
    }

    /// <summary>Checks that a range of sources can be read by float instructions.</summary>
    /// <param name="sources">The sources.</param>
    /// <param name="first">The first position to check.</param>
    /// <param name="count">The position after the last one to check.</param>
    /// <returns>Whether every source in the range is a float register.</returns>
    private static bool AreFloatSources(in ShaderSources sources, int first, int count)
    {
        for (var i = first; i < count; i++)
        {
            if (!IsFloatSource(sources.Get(i).Type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the operands of a texture instruction.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="control">The control bits.</param>
    /// <param name="sources">The sources.</param>
    /// <returns>Whether the operands are valid.</returns>
    private static bool ValidateTexture(ShaderOpcode opcode, byte control, in ShaderSources sources)
    {
        if (opcode == ShaderOpcode.Texkill)
        {
            return true;
        }

        if (opcode == ShaderOpcode.Texld && (control & ~TextureLoadControls) != 0)
        {
            return false;
        }

        return IsFloatSource(sources.First.Type) && sources.Second.Type == ShaderRegisterType.Sampler && AreFloatSources(in sources, FirstExtraSource, sources.Count);
    }

    /// <summary>Checks the operands of a flow control instruction or a label.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="control">The comparison code.</param>
    /// <param name="sources">The sources.</param>
    /// <returns>Whether the operands are valid.</returns>
    private static bool ValidateControlFlow(ShaderOpcode opcode, byte control, in ShaderSources sources) => opcode switch
    {
        ShaderOpcode.If => sources.First.Type is ShaderRegisterType.ConstBool or ShaderRegisterType.Predicate,
        ShaderOpcode.Breakp => sources.First.Type == ShaderRegisterType.Predicate,
        ShaderOpcode.Ifc or ShaderOpcode.Breakc => control is >= 1 and <= LastComparison && AreFloatSources(in sources, 0, sources.Count),
        ShaderOpcode.Rep => sources.First.Type == ShaderRegisterType.ConstInt,
        ShaderOpcode.Loop => sources.First.Type == ShaderRegisterType.Loop && sources.Second.Type == ShaderRegisterType.ConstInt,
        ShaderOpcode.Call or ShaderOpcode.Label => sources.First.Type == ShaderRegisterType.Label,
        ShaderOpcode.Callnz => sources.First.Type == ShaderRegisterType.Label && sources.Second.Type is ShaderRegisterType.ConstBool or ShaderRegisterType.Predicate,
        _ => true,
    };

    /// <summary>Reads and validates the register named by an operand token.</summary>
    /// <param name="token">The operand token.</param>
    /// <returns>The register type and number.</returns>
    private (ShaderRegisterType Type, int Index) ReadRegister(uint token)
    {
        if ((token & ShaderTokens.ParameterMarker) == 0)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader instruction operand is not a parameter token.");
        }

        var type = DecodeType(token);
        var index = (int)(token & ShaderTokens.RegisterNumberMask);
        if (index >= ShaderRegisterFile.GetLimit(type, _major))
        {
            throw ShaderBytecodeReader.Invalid($"The pixel shader register {type} {index} is not available in this pixel shader version.");
        }

        return (type, index);
    }

    /// <summary>Reads a destination operand.</summary>
    /// <param name="cursor">The index of the operand token, advanced past it.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <param name="modifiers">The destination modifiers.</param>
    /// <returns>The operand.</returns>
    private ShaderOperand ReadDestination(ref int cursor, int end, out ShaderDestinationModifiers modifiers)
    {
        if (cursor >= end)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.TruncatedMessage);
        }

        var token = _tokens[cursor];
        cursor++;
        var (type, index) = ReadRegister(token);
        var mask = (byte)((token >> ShaderTokens.WriteMaskShift) & ShaderTokens.WriteMaskMask);
        var flags = (token >> ShaderTokens.DestinationModifierShift) & ShaderTokens.DestinationModifierMask;
        if ((token & ShaderTokens.RelativeFlag) != 0 || mask == 0 || (flags & ~DefinedDestinationModifiers) != 0)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader destination operand is not valid.");
        }

        var shift = (int)((token >> ShaderTokens.ResultShiftShift) & ShaderTokens.ResultShiftMask);
        if (shift >= FirstNegativeShift)
        {
            shift -= ShaderTokens.ResultShiftRange;
        }

        modifiers = new((flags & ShaderTokens.SaturateFlag) != 0, (flags & ShaderTokens.PartialPrecisionFlag) != 0, shift);
        return new(type, index, mask, ShaderSourceModifier.None, false);
    }

    /// <summary>Reads a source operand, including the loop counter token of a relatively addressed register.</summary>
    /// <param name="cursor">The index of the operand token, advanced past it.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The operand.</returns>
    private ShaderOperand ReadSource(ref int cursor, int end)
    {
        var token = _tokens[cursor];
        cursor++;
        var (type, index) = ReadRegister(token);
        var relative = (token & ShaderTokens.RelativeFlag) != 0;
        if (relative)
        {
            ReadRelativeAddress(type, ref cursor, end);
        }

        var swizzle = (byte)((token >> ShaderTokens.SwizzleShift) & ShaderTokens.SwizzleMask);
        var modifier = (ShaderSourceModifier)((token >> ShaderTokens.SourceModifierShift) & ShaderTokens.SourceModifierMask);
        if (!IsKnownModifier(modifier))
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader source modifier is not supported.");
        }

        return new(type, index, swizzle, modifier, relative);
    }

    /// <summary>Reads the address token that follows a relatively addressed source and checks that it is the loop counter.</summary>
    /// <param name="type">The type of the addressed register.</param>
    /// <param name="cursor">The index of the address token, advanced past it.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    private void ReadRelativeAddress(ShaderRegisterType type, ref int cursor, int end)
    {
        if (cursor >= end || _major < ShaderTokens.ShaderModelThree || type is not (ShaderRegisterType.Const or ShaderRegisterType.Input))
        {
            throw ShaderBytecodeReader.Invalid("Relative addressing is not valid here in this pixel shader.");
        }

        var addressToken = _tokens[cursor];
        cursor++;
        ShaderBytecodeReader.Require(ReadRegister(addressToken).Type == ShaderRegisterType.Loop, "Relative addressing must use the loop counter.");
    }
}
