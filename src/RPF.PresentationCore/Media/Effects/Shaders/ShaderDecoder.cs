// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Decodes the tokens of one shader into instructions.</summary>
internal sealed partial class ShaderDecoder
{
    /// <summary>The number of float values of a float constant definition.</summary>
    private const int ConstantValueCount = 4;

    /// <summary>The texture type of a two dimensional sampler declaration.</summary>
    private const uint TwoDimensionalSampler = 2;

    /// <summary>The tokens of the shader.</summary>
    private readonly uint[] _tokens;

    /// <summary>Every statement in file order.</summary>
    private readonly List<ShaderInstruction> _statements = [];

    /// <summary>The index of the next token to read.</summary>
    private int _position;

    /// <summary>The major shader model version.</summary>
    private int _major;

    /// <summary>The minor shader model version.</summary>
    private int _minor;

    /// <summary>Initializes a new instance of the <see cref="ShaderDecoder"/> class.</summary>
    /// <param name="tokens">The tokens of the shader.</param>
    internal ShaderDecoder(uint[] tokens) => _tokens = tokens;

    /// <summary>Decodes the whole shader.</summary>
    /// <returns>The validated program.</returns>
    internal ShaderProgram Decode()
    {
        ReadVersion();
        var ended = false;
        while (!ended && _position < _tokens.Length)
        {
            ended = ReadStatement();
        }

        if (!ended)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.MissingEndMessage);
        }

        var statements = _statements.ToArray();
        var code = ShaderFlowResolver.Resolve(statements);
        return new(_major, _minor, statements, code);
    }

    /// <summary>Reads the instruction token that the register tokens of an instruction follow.</summary>
    /// <param name="opcode">The opcode in the token.</param>
    /// <returns>The description of the opcode.</returns>
    private static ShaderOpcodeInfo LookUp(uint opcode)
    {
        if (!ShaderOpcodeInfo.TryGet(opcode, out var info))
        {
            throw ShaderBytecodeReader.Invalid($"The pixel shader instruction {opcode} is not supported.");
        }

        return info;
    }

    /// <summary>Tells whether an instruction needs ps_2_x or ps_3_0: flow control, predication, derivatives and gradient loads.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="predicated">Whether the instruction is predicated.</param>
    /// <returns>Whether the model must be ps_2_x or later.</returns>
    private static bool NeedsExtendedModel(ShaderOpcode opcode, bool predicated) =>
        predicated || ShaderOpcodeInfo.GetFamily(opcode) is ShaderOpFamily.Branch or ShaderOpFamily.Loop or ShaderOpFamily.Call ||
        opcode is ShaderOpcode.Dsx or ShaderOpcode.Dsy or ShaderOpcode.Texldd or ShaderOpcode.Setp or ShaderOpcode.Breakp;

    /// <summary>Reads and checks the version token.</summary>
    private void ReadVersion()
    {
        if (!ShaderBytecodeReader.TryReadVersion(_tokens[0], out _major, out _minor) || !ShaderBytecodeReader.IsSupportedVersion(_major, _minor))
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.UnsupportedVersionMessage);
        }

        _position = 1;
    }

    /// <summary>Reads one comment, instruction or the end token.</summary>
    /// <returns>Whether the end token was read.</returns>
    private bool ReadStatement()
    {
        var token = _tokens[_position];
        if (token == ShaderTokens.End)
        {
            _position++;
            return true;
        }

        var opcode = token & ShaderTokens.OpcodeMask;
        if (opcode == ShaderTokens.CommentOpcode)
        {
            SkipComment(token);
            return false;
        }

        if (_statements.Count >= ShaderBytecodeReader.MaximumStatements)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.TooLongMessage);
        }

        _statements.Add(ReadInstruction(token, opcode));
        return false;
    }

    /// <summary>Skips a comment, such as the constant table.</summary>
    /// <param name="token">The comment token.</param>
    private void SkipComment(uint token)
    {
        var length = (int)((token >> ShaderTokens.CommentLengthShift) & ShaderTokens.CommentLengthMask);
        if (_position + 1 + length > _tokens.Length)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.TruncatedMessage);
        }

        _position += 1 + length;
    }

    /// <summary>Reads the operands of one instruction.</summary>
    /// <param name="token">The instruction token.</param>
    /// <param name="opcode">The opcode in the token.</param>
    /// <returns>The instruction.</returns>
    private ShaderInstruction ReadInstruction(uint token, uint opcode)
    {
        var info = LookUp(opcode);
        var predicated = (token & ShaderTokens.PredicatedFlag) != 0;
        CheckVersion(info.Opcode, predicated);
        var length = (int)((token >> ShaderTokens.LengthShift) & ShaderTokens.LengthMask);
        var end = _position + 1 + length;
        if (end > _tokens.Length)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.TruncatedMessage);
        }

        var control = (byte)((token >> ShaderTokens.ControlShift) & ShaderTokens.ControlMask);
        var cursor = _position + 1;
        var instruction = ReadOperands(in info, control, predicated, ref cursor, end);
        if (cursor != end)
        {
            throw ShaderBytecodeReader.Invalid($"The pixel shader instruction {info.Mnemonic} has the wrong length.");
        }

        _position = end;
        return instruction;
    }

    /// <summary>Reads the operands of a declaration, definition or executable instruction.</summary>
    /// <param name="info">The description of the opcode.</param>
    /// <param name="control">The instruction specific control bits.</param>
    /// <param name="predicated">Whether the instruction ends with a predicate operand.</param>
    /// <param name="cursor">The index of the first operand token, advanced past the operands.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The instruction.</returns>
    private ShaderInstruction ReadOperands(in ShaderOpcodeInfo info, byte control, bool predicated, ref int cursor, int end)
    {
        if (info.Opcode is ShaderOpcode.Dcl or ShaderOpcode.Def or ShaderOpcode.Defi or ShaderOpcode.Defb)
        {
            ShaderBytecodeReader.Require(!predicated, "A pixel shader declaration or definition cannot be predicated.");
            return info.Opcode == ShaderOpcode.Dcl ? ReadDeclaration(ref cursor, end) : ReadDefinition(info.Opcode, ref cursor, end);
        }

        return ReadOperation(in info, control, predicated, ref cursor, end);
    }

    /// <summary>Checks that the shader model allows an opcode.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="predicated">Whether the instruction is predicated.</param>
    private void CheckVersion(ShaderOpcode opcode, bool predicated)
    {
        var allowed = opcode == ShaderOpcode.Texldl
            ? _major >= ShaderTokens.ShaderModelThree
            : !NeedsExtendedModel(opcode, predicated) || _major >= ShaderTokens.ShaderModelThree || _minor >= 1;
        ShaderBytecodeReader.Require(allowed, $"The instruction {opcode} is not available in this pixel shader version.");
    }

    /// <summary>Reads a register declaration.</summary>
    /// <param name="cursor">The index of the first operand token, advanced past the operands.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The declaration.</returns>
    private ShaderInstruction ReadDeclaration(ref int cursor, int end)
    {
        if (cursor >= end)
        {
            throw ShaderBytecodeReader.Invalid(ShaderBytecodeReader.TruncatedMessage);
        }

        var usageToken = _tokens[cursor];
        cursor++;
        var destination = ReadDestination(ref cursor, end, out _);
        var textureType = (usageToken >> ShaderTokens.SamplerTypeShift) & ShaderTokens.SamplerTypeMask;
        if (destination.Type == ShaderRegisterType.Sampler && textureType != TwoDimensionalSampler)
        {
            throw ShaderBytecodeReader.Invalid("Only two dimensional pixel shader samplers are supported.");
        }

        var usage = usageToken & ShaderTokens.UsageMask;
        var usageIndex = (usageToken >> ShaderTokens.UsageIndexShift) & ShaderTokens.UsageIndexMask;
        return new(ShaderOpcode.Dcl, 0, destination, default, default) { Immediate = new(usage, usageIndex, textureType, 0) };
    }

    /// <summary>Reads a constant definition.</summary>
    /// <param name="opcode">The definition opcode.</param>
    /// <param name="cursor">The index of the first operand token, advanced past the operands.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The definition.</returns>
    private ShaderInstruction ReadDefinition(ShaderOpcode opcode, ref int cursor, int end)
    {
        var destination = ReadDestination(ref cursor, end, out _);
        var count = opcode == ShaderOpcode.Defb ? 1 : ConstantValueCount;
        var expected = opcode switch
        {
            ShaderOpcode.Def => ShaderRegisterType.Const,
            ShaderOpcode.Defi => ShaderRegisterType.ConstInt,
            _ => ShaderRegisterType.ConstBool,
        };

        if (cursor + count != end || destination.Type != expected)
        {
            throw ShaderBytecodeReader.Invalid("A pixel shader constant definition is not valid.");
        }

        Span<float> values = stackalloc float[ConstantValueCount];
        for (var i = 0; i < count; i++)
        {
            values[i] = ConvertConstant(opcode, _tokens[cursor]);
            cursor++;
        }

        return new(opcode, 0, destination, default, default) { Immediate = new(values) };
    }

    /// <summary>Reads an executable instruction.</summary>
    /// <param name="info">The description of the opcode.</param>
    /// <param name="control">The instruction specific control bits.</param>
    /// <param name="predicated">Whether the instruction ends with a predicate operand.</param>
    /// <param name="cursor">The index of the first operand token, advanced past the operands.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The instruction.</returns>
    private ShaderInstruction ReadOperation(in ShaderOpcodeInfo info, byte control, bool predicated, ref int cursor, int end)
    {
        var destination = default(ShaderOperand);
        var modifiers = default(ShaderDestinationModifiers);
        if (info.HasDestination)
        {
            destination = ReadDestination(ref cursor, end, out modifiers);
        }

        var count = 0;
        Span<ShaderOperand> operands = stackalloc ShaderOperand[ShaderTokens.ComponentCount];
        var sourceEnd = predicated ? end - 1 : end;
        while (cursor < sourceEnd && count < ShaderTokens.ComponentCount)
        {
            operands[count] = ReadSource(ref cursor, end);
            count++;
        }

        var predicate = predicated ? ReadPredicate(ref cursor, end) : default;

        if (count < info.MinSources || count > info.MaxSources)
        {
            throw ShaderBytecodeReader.Invalid($"The pixel shader instruction {info.Mnemonic} has the wrong number of operands.");
        }

        var sources = new ShaderSources(count, operands[0], operands[1], operands[2], operands[3]);
        ValidateOperation(in info, control, destination, in sources);
        return new(info.Opcode, control, destination, modifiers, in sources) { IsPredicated = predicated, Predicate = predicate };
    }

    /// <summary>Reads the predicate operand that ends a predicated instruction.</summary>
    /// <param name="cursor">The index of the predicate token, advanced past it.</param>
    /// <param name="end">The index after the last token of the instruction.</param>
    /// <returns>The predicate operand.</returns>
    private ShaderOperand ReadPredicate(ref int cursor, int end)
    {
        ShaderBytecodeReader.Require(cursor < end, ShaderBytecodeReader.TruncatedMessage);
        var predicate = ReadSource(ref cursor, end);
        ShaderBytecodeReader.Require(predicate.Type == ShaderRegisterType.Predicate, "The predicate operand of a pixel shader instruction must be p0.");
        return predicate;
    }
}
