// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using RPF.Presentation.Shaders;

namespace RPF.Media.Tests;

/// <summary>Assembles Direct3D 9 pixel shader assembly text into bytecode, so that tests need no shader compiler.</summary>
internal static class ShaderAssembler
{
    /// <summary>The prefix of a version line.</summary>
    private const string VersionPrefix = "ps_";

    /// <summary>The prefix of a declaration.</summary>
    private const string DeclarationPrefix = "dcl";

    /// <summary>The separator of the parts of a mnemonic.</summary>
    private const char MnemonicSeparator = '_';

    /// <summary>The first line of the swizzle letters, which index the component.</summary>
    private const string ComponentLetters = "xyzw";

    /// <summary>The number of tokens that follow a declaration instruction token.</summary>
    private const uint DeclarationLength = 2;

    /// <summary>The usage token of a sampler declaration for a two dimensional texture.</summary>
    private const uint TwoDimensionalUsage = 2;

    /// <summary>The text that starts a relatively addressed register.</summary>
    private const string RelativeStart = "[aL";

    /// <summary>The prefix of the name of a colour output register.</summary>
    private const string ColorOutPrefix = "oC";

    /// <summary>The length of the prefix that takes the complement of a source.</summary>
    private const int ComplementPrefixLength = 2;

    /// <summary>The suffix of a destination that doubles the result.</summary>
    private const string DoubleSuffix = "x2";

    /// <summary>The suffix of a destination that halves the result.</summary>
    private const string HalveSuffix = "d2";

    /// <summary>The value the result shift takes for a doubled result, in four bits.</summary>
    private const uint DoubledShift = 1;

    /// <summary>The value the result shift takes for a halved result, in four bits.</summary>
    private const uint HalvedShift = 0xF;

    /// <summary>The mnemonic of a texture load that projects.</summary>
    private const string TextureProject = "texldp";

    /// <summary>The mnemonic of a texture load that biases.</summary>
    private const string TextureBias = "texldb";

    /// <summary>Assembles shader text.</summary>
    /// <param name="source">The assembly, one statement per line. A double slash starts a comment.</param>
    /// <returns>The bytecode.</returns>
    internal static byte[] Assemble(string source)
    {
        var tokens = new List<uint>();
        foreach (var raw in source.Split('\n'))
        {
            var comment = raw.IndexOf("//", StringComparison.Ordinal);
            var line = (comment < 0 ? raw : raw[..comment]).Trim();
            if (line.Length != 0)
            {
                AssembleLine(line, tokens);
            }
        }

        tokens.Add(ShaderTokens.End);
        return ToBytes(tokens);
    }

    /// <summary>Converts tokens to bytecode.</summary>
    /// <param name="tokens">The tokens.</param>
    /// <returns>The little-endian bytes.</returns>
    internal static byte[] ToBytes(List<uint> tokens)
    {
        var bytes = new byte[tokens.Count * ShaderTokens.TokenSize];
        for (var i = 0; i < tokens.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * ShaderTokens.TokenSize), tokens[i]);
        }

        return bytes;
    }

    /// <summary>Encodes a register token.</summary>
    /// <param name="type">The register type.</param>
    /// <param name="index">The register number.</param>
    /// <param name="components">The write mask or swizzle, already shifted into place.</param>
    /// <returns>The token without modifiers.</returns>
    internal static uint EncodeRegister(ShaderRegisterType type, int index, uint components)
    {
        var low = ((uint)type & ShaderTokens.RegisterTypeMask) << ShaderTokens.RegisterTypeShift;
        var high = ((uint)type << ShaderTokens.RegisterTypeHighShift) & ShaderTokens.RegisterTypeHighMask;
        return ShaderTokens.ParameterMarker | low | high | (uint)index | components;
    }

    /// <summary>Assembles one line.</summary>
    /// <param name="line">The line, without comment.</param>
    /// <param name="tokens">The tokens so far.</param>
    private static void AssembleLine(string line, List<uint> tokens)
    {
        var predicate = string.Empty;
        if (line.StartsWith('('))
        {
            var close = line.IndexOf(')', StringComparison.Ordinal);
            predicate = line[1..close];
            line = line[(close + 1)..].TrimStart();
        }

        var space = line.IndexOf(' ');
        var head = space < 0 ? line : line[..space];
        var operands = space < 0 ? [] : line[(space + 1)..].Split(',', StringSplitOptions.TrimEntries);
        if (head.StartsWith(VersionPrefix, StringComparison.Ordinal))
        {
            tokens.Add(EncodeVersion(head));
        }
        else if (head.StartsWith(DeclarationPrefix, StringComparison.Ordinal))
        {
            AssembleDeclaration(head, operands, tokens);
        }
        else if (head is "def" or "defi" or "defb")
        {
            AssembleDefinition(head, operands, tokens);
        }
        else
        {
            AssembleInstruction(head, operands, tokens, predicate);
        }
    }

    /// <summary>Encodes a version line.</summary>
    /// <param name="head">The version, such as ps_2_0 or ps_2_x.</param>
    /// <returns>The version token.</returns>
    private static uint EncodeVersion(string head)
    {
        var parts = head.Split(MnemonicSeparator);
        var major = uint.Parse(parts[1], CultureInfo.InvariantCulture);
        var minor = parts[2] == "x" ? 1U : uint.Parse(parts[2], CultureInfo.InvariantCulture);
        return ShaderTokens.PixelShaderMarker | (major << ShaderTokens.MajorVersionShift) | minor;
    }

    /// <summary>Assembles a register declaration.</summary>
    /// <param name="head">The mnemonic with its usage suffix.</param>
    /// <param name="operands">The operands.</param>
    /// <param name="tokens">The tokens so far.</param>
    private static void AssembleDeclaration(string head, string[] operands, List<uint> tokens)
    {
        var suffix = head.Length > DeclarationPrefix.Length ? head[(DeclarationPrefix.Length + 1)..] : string.Empty;
        var usageToken = ShaderTokens.ParameterMarker;
        if (suffix == "2d")
        {
            usageToken |= TwoDimensionalUsage << ShaderTokens.SamplerTypeShift;
        }
        else if (suffix.Length != 0)
        {
            usageToken |= EncodeUsage(suffix);
        }

        var destination = ParseDestination(operands[0], out _);
        tokens.Add((DeclarationLength << ShaderTokens.LengthShift) | (uint)ShaderOpcode.Dcl);
        tokens.Add(usageToken);
        tokens.Add(destination);
    }

    /// <summary>Encodes the usage and usage index of a declaration suffix.</summary>
    /// <param name="suffix">The suffix, such as texcoord1.</param>
    /// <returns>The usage bits of the usage token.</returns>
    private static uint EncodeUsage(string suffix)
    {
        var digits = suffix.Length;
        while (digits > 0 && char.IsDigit(suffix[digits - 1]))
        {
            digits--;
        }

        var usage = ShaderDisassembler.GetUsageValue(suffix[..digits]);
        var index = digits == suffix.Length ? 0U : uint.Parse(suffix[digits..], CultureInfo.InvariantCulture);
        return (uint)usage | (index << ShaderTokens.UsageIndexShift);
    }

    /// <summary>Assembles a constant definition.</summary>
    /// <param name="head">The mnemonic.</param>
    /// <param name="operands">The operands.</param>
    /// <param name="tokens">The tokens so far.</param>
    private static void AssembleDefinition(string head, string[] operands, List<uint> tokens)
    {
        var opcode = head switch
        {
            "def" => ShaderOpcode.Def,
            "defi" => ShaderOpcode.Defi,
            _ => ShaderOpcode.Defb,
        };

        var values = new List<uint>();
        for (var i = 1; i < operands.Length; i++)
        {
            values.Add(EncodeConstant(opcode, operands[i]));
        }

        tokens.Add(((uint)(values.Count + 1) << ShaderTokens.LengthShift) | (uint)opcode);
        tokens.Add(ParseDestination(operands[0], out _));
        tokens.AddRange(values);
    }

    /// <summary>Encodes one value of a constant definition.</summary>
    /// <param name="opcode">The definition opcode.</param>
    /// <param name="text">The value.</param>
    /// <returns>The token.</returns>
    private static uint EncodeConstant(ShaderOpcode opcode, string text) => opcode switch
    {
        ShaderOpcode.Def => BitConverter.SingleToUInt32Bits(float.Parse(text, CultureInfo.InvariantCulture)),
        ShaderOpcode.Defb => text == "true" ? 1U : 0U,
        _ => (uint)int.Parse(text, CultureInfo.InvariantCulture),
    };

    /// <summary>Assembles an executable instruction.</summary>
    /// <param name="head">The mnemonic with its suffixes.</param>
    /// <param name="operands">The operands.</param>
    /// <param name="tokens">The tokens so far.</param>
    /// <param name="predicate">The predicate operand of a predicated instruction, such as p0.x or !p0.x, or empty.</param>
    private static void AssembleInstruction(string head, string[] operands, List<uint> tokens, string predicate)
    {
        var parts = head.Split(MnemonicSeparator);
        var shape = ParseMnemonic(parts, out var control, out var destinationBits);
        var body = new List<uint>();
        var first = 0;
        if (shape.HasDestination)
        {
            body.Add(ParseDestination(operands[0], out _) | destinationBits);
            first = 1;
        }

        for (var i = first; i < operands.Length; i++)
        {
            AppendSource(operands[i], body);
        }

        var flag = predicate.Length == 0 ? 0 : ShaderTokens.PredicatedFlag;
        if (predicate.Length != 0)
        {
            AppendSource(predicate, body);
        }

        tokens.Add(((uint)body.Count << ShaderTokens.LengthShift) | (control << ShaderTokens.ControlShift) | (uint)shape.Opcode | flag);
        tokens.AddRange(body);
    }

    /// <summary>Reads the opcode, control bits and destination modifier bits from the parts of a mnemonic.</summary>
    /// <param name="parts">The mnemonic split at its underscores.</param>
    /// <param name="control">The control bits.</param>
    /// <param name="destinationBits">The destination modifier and shift bits, already shifted into place.</param>
    /// <returns>The opcode description.</returns>
    private static ShaderOpcodeInfo ParseMnemonic(string[] parts, out uint control, out uint destinationBits)
    {
        control = 0;
        destinationBits = 0;
        var name = parts[0];
        if (name is TextureProject or TextureBias)
        {
            control = name == TextureProject ? ShaderTokens.ProjectControl : ShaderTokens.BiasControl;
            name = "texld";
        }

        var comparison = 0;
        for (var i = 1; i < parts.Length; i++)
        {
            ApplySuffix(parts[i], ref comparison, ref destinationBits);
        }

        _ = ShaderOpcodeInfo.TryGetByMnemonic(name, out var info);
        if (comparison == 0)
        {
            return info;
        }

        control = (uint)comparison;
        if (info.Opcode != ShaderOpcode.Setp)
        {
            info = ShaderOpcodeInfo.TryGet(info.Opcode == ShaderOpcode.If ? (uint)ShaderOpcode.Ifc : (uint)ShaderOpcode.Breakc, out var comparing) ? comparing : info;
        }

        return info;
    }

    /// <summary>Applies one suffix of a mnemonic.</summary>
    /// <param name="suffix">The suffix.</param>
    /// <param name="comparison">The comparison code, which a comparison suffix sets.</param>
    /// <param name="destinationBits">The destination bits, which a modifier suffix sets.</param>
    private static void ApplySuffix(string suffix, ref int comparison, ref uint destinationBits)
    {
        if (suffix == "sat")
        {
            destinationBits |= ShaderTokens.SaturateFlag << ShaderTokens.DestinationModifierShift;
        }
        else if (suffix == "pp")
        {
            destinationBits |= ShaderTokens.PartialPrecisionFlag << ShaderTokens.DestinationModifierShift;
        }
        else if (suffix == DoubleSuffix)
        {
            destinationBits |= DoubledShift << ShaderTokens.ResultShiftShift;
        }
        else if (suffix == HalveSuffix)
        {
            destinationBits |= HalvedShift << ShaderTokens.ResultShiftShift;
        }
        else
        {
            comparison = ShaderDisassembler.GetComparisonCode(suffix);
        }
    }

    /// <summary>Parses a destination operand.</summary>
    /// <param name="text">The operand, such as r0.xy.</param>
    /// <param name="mask">The write mask.</param>
    /// <returns>The destination token.</returns>
    private static uint ParseDestination(string text, out uint mask)
    {
        var dot = text.IndexOf('.');
        var name = dot < 0 ? text : text[..dot];
        mask = ShaderTokens.FullWriteMask;
        if (dot >= 0)
        {
            mask = 0;
            foreach (var letter in text[(dot + 1)..])
            {
                mask |= 1U << ComponentLetters.IndexOf(letter, StringComparison.Ordinal);
            }
        }

        ParseRegister(name, out var type, out var index, out _);
        return EncodeRegister(type, index, mask << ShaderTokens.WriteMaskShift);
    }

    /// <summary>Appends the tokens of a source operand.</summary>
    /// <param name="text">The operand, such as -c0_abs.xyz.</param>
    /// <param name="body">The tokens of the instruction.</param>
    private static void AppendSource(string text, List<uint> body)
    {
        var invert = text.StartsWith('!');
        var negate = text.StartsWith('-');
        var complement = text.StartsWith("1-", StringComparison.Ordinal);
        var skip = negate || invert ? 1 : 0;
        skip = complement ? ComplementPrefixLength : skip;
        var trimmed = text[skip..];
        var dot = trimmed.LastIndexOf('.');
        var swizzle = dot < 0 ? ShaderTokens.IdentitySwizzle : EncodeSwizzle(trimmed[(dot + 1)..]);
        var name = dot < 0 ? trimmed : trimmed[..dot];
        var underscore = name.IndexOf(MnemonicSeparator, StringComparison.Ordinal);
        var suffix = underscore < 0 ? string.Empty : name[(underscore + 1)..];
        name = underscore < 0 ? name : name[..underscore];
        ParseRegister(name, out var type, out var index, out var relative);
        var modifier = GetSourceModifier(complement, invert, suffix, negate);
        var token = EncodeRegister(type, index, (uint)swizzle << ShaderTokens.SwizzleShift) | ((uint)modifier << ShaderTokens.SourceModifierShift);
        body.Add(relative ? token | ShaderTokens.RelativeFlag : token);
        AppendRelativeAddress(body, relative);
    }

    /// <summary>Gets the modifier of a source operand from its prefixes and suffix.</summary>
    /// <param name="complement">Whether a one minus prefix precedes the register.</param>
    /// <param name="invert">Whether a predicate negation precedes the register.</param>
    /// <param name="suffix">The suffix after the register name.</param>
    /// <param name="negate">Whether a minus sign precedes the register.</param>
    /// <returns>The modifier.</returns>
    private static ShaderSourceModifier GetSourceModifier(bool complement, bool invert, string suffix, bool negate)
    {
        if (invert)
        {
            return ShaderSourceModifier.Not;
        }

        return complement ? ShaderSourceModifier.Complement : GetModifier(suffix, negate);
    }

    /// <summary>Appends the loop counter token that follows a relatively addressed source.</summary>
    /// <param name="body">The tokens of the instruction.</param>
    /// <param name="relative">Whether the source is relatively addressed.</param>
    private static void AppendRelativeAddress(List<uint> body, bool relative)
    {
        if (!relative)
        {
            return;
        }

        body.Add(EncodeRegister(ShaderRegisterType.Loop, 0, (uint)ShaderTokens.IdentitySwizzle << ShaderTokens.SwizzleShift));
    }

    /// <summary>Gets the source modifier for a suffix.</summary>
    /// <param name="suffix">The suffix after the register name, such as abs.</param>
    /// <param name="negate">Whether a minus sign precedes the register.</param>
    /// <returns>The modifier.</returns>
    private static ShaderSourceModifier GetModifier(string suffix, bool negate) => suffix switch
    {
        "abs" => negate ? ShaderSourceModifier.AbsoluteNegate : ShaderSourceModifier.Absolute,
        "bias" => negate ? ShaderSourceModifier.BiasNegate : ShaderSourceModifier.Bias,
        "bx2" => negate ? ShaderSourceModifier.SignNegate : ShaderSourceModifier.Sign,
        "x2" => negate ? ShaderSourceModifier.Times2Negate : ShaderSourceModifier.Times2,
        _ => negate ? ShaderSourceModifier.Negate : ShaderSourceModifier.None,
    };

    /// <summary>Encodes a swizzle, repeating the last letter to fill four components.</summary>
    /// <param name="letters">The letters after the dot.</param>
    /// <returns>The packed swizzle.</returns>
    private static byte EncodeSwizzle(string letters)
    {
        var packed = 0;
        for (var i = 0; i < ShaderTokens.ComponentCount; i++)
        {
            var letter = letters[Math.Min(i, letters.Length - 1)];
            packed |= ComponentLetters.IndexOf(letter, StringComparison.Ordinal) << (i * ShaderTokens.SwizzleComponentBits);
        }

        return (byte)packed;
    }

    /// <summary>Parses a register name.</summary>
    /// <param name="name">The name, such as r0, oC0, c[aL+2] or vPos.</param>
    /// <param name="type">The register type.</param>
    /// <param name="index">The register number.</param>
    /// <param name="relative">Whether the loop counter is added.</param>
    private static void ParseRegister(string name, out ShaderRegisterType type, out int index, out bool relative)
    {
        relative = name.Contains(RelativeStart, StringComparison.Ordinal);
        index = 0;
        if (relative)
        {
            type = name[0] == 'v' ? ShaderRegisterType.Input : ShaderRegisterType.Const;
            var plus = name.IndexOf('+', StringComparison.Ordinal);
            index = plus < 0 ? 0 : int.Parse(name[(plus + 1)..^1], CultureInfo.InvariantCulture);
            return;
        }

        type = ParseSpecialRegister(name, ref index) ?? ParseNumberedRegister(name, ref index);
    }

    /// <summary>Parses the registers that have a fixed name.</summary>
    /// <param name="name">The name.</param>
    /// <param name="index">The register number, which a color output sets.</param>
    /// <returns>The type, or null when the name is not a fixed name.</returns>
    private static ShaderRegisterType? ParseSpecialRegister(string name, ref int index)
    {
        if (name.StartsWith(ColorOutPrefix, StringComparison.Ordinal))
        {
            index = int.Parse(name[ColorOutPrefix.Length..], CultureInfo.InvariantCulture);
            return ShaderRegisterType.ColorOut;
        }

        index = name == "vFace" ? 1 : index;
        return name switch
        {
            "oDepth" => ShaderRegisterType.DepthOut,
            "aL" => ShaderRegisterType.Loop,
            "vPos" or "vFace" => ShaderRegisterType.MiscType,
            _ => null,
        };
    }

    /// <summary>Parses a register named by a letter and a number.</summary>
    /// <param name="name">The name.</param>
    /// <param name="index">The register number.</param>
    /// <returns>The type.</returns>
    private static ShaderRegisterType ParseNumberedRegister(string name, ref int index)
    {
        index = int.Parse(name[1..], CultureInfo.InvariantCulture);
        return name[0] switch
        {
            'r' => ShaderRegisterType.Temp,
            'v' => ShaderRegisterType.Input,
            'c' => ShaderRegisterType.Const,
            't' => ShaderRegisterType.Texture,
            'i' => ShaderRegisterType.ConstInt,
            'b' => ShaderRegisterType.ConstBool,
            's' => ShaderRegisterType.Sampler,
            'p' => ShaderRegisterType.Predicate,
            _ => ShaderRegisterType.Label,
        };
    }
}
