// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Shaders;

/// <summary>Writes a validated shader as Direct3D assembly text, which the test assembler reads back.</summary>
internal static class ShaderDisassembler
{
    /// <summary>The component letters in swizzle order.</summary>
    private const string ComponentLetters = "xyzw";

    /// <summary>The separator between the operands of an instruction.</summary>
    private const string OperandSeparator = ", ";

    /// <summary>The comparison names, indexed by the comparison code.</summary>
    private static readonly string[] Comparisons = [string.Empty, "gt", "eq", "ge", "lt", "ne", "le"];

    /// <summary>The names of the declaration usages, indexed by the usage value.</summary>
    private static readonly string[] Usages =
    [
        "position", "blendweight", "blendindices", "normal", "psize", "texcoord", "tangent", "binormal", "tessfactor", "positiont", "color", "fog", "depth", "sample",
    ];

    /// <summary>Gets the name of a declaration usage.</summary>
    /// <param name="usage">The usage value.</param>
    /// <returns>The lower case name, or an empty string for a value that is not defined.</returns>
    internal static string GetUsageName(int usage) => (uint)usage < (uint)Usages.Length ? Usages[usage] : string.Empty;

    /// <summary>Gets the usage value of a declaration usage name.</summary>
    /// <param name="name">The lower case name.</param>
    /// <returns>The usage value, or minus one when the name is not defined.</returns>
    internal static int GetUsageValue(string name) => Array.IndexOf(Usages, name);

    /// <summary>Gets the comparison code of a comparison name.</summary>
    /// <param name="name">The lower case name, such as gt.</param>
    /// <returns>The code from one through six, or zero when the name is not defined.</returns>
    internal static int GetComparisonCode(string name) => name.Length == 0 ? 0 : Math.Max(Array.IndexOf(Comparisons, name), 0);

    /// <summary>Gets the name of a register.</summary>
    /// <param name="type">The register type.</param>
    /// <param name="index">The register number.</param>
    /// <returns>The name, such as r0 or oC0.</returns>
    internal static string GetRegisterName(ShaderRegisterType type, int index) => type switch
    {
        ShaderRegisterType.Temp => string.Create(CultureInfo.InvariantCulture, $"r{index}"),
        ShaderRegisterType.Input => string.Create(CultureInfo.InvariantCulture, $"v{index}"),
        ShaderRegisterType.Const => string.Create(CultureInfo.InvariantCulture, $"c{index}"),
        ShaderRegisterType.Texture => string.Create(CultureInfo.InvariantCulture, $"t{index}"),
        ShaderRegisterType.ConstInt => string.Create(CultureInfo.InvariantCulture, $"i{index}"),
        ShaderRegisterType.ColorOut => string.Create(CultureInfo.InvariantCulture, $"oC{index}"),
        ShaderRegisterType.DepthOut => "oDepth",
        ShaderRegisterType.Sampler => string.Create(CultureInfo.InvariantCulture, $"s{index}"),
        ShaderRegisterType.ConstBool => string.Create(CultureInfo.InvariantCulture, $"b{index}"),
        ShaderRegisterType.Loop => "aL",
        ShaderRegisterType.Predicate => "p0",
        ShaderRegisterType.MiscType => index == 0 ? "vPos" : "vFace",
        _ => string.Create(CultureInfo.InvariantCulture, $"l{index}"),
    };

    /// <summary>Writes a shader as assembly text.</summary>
    /// <param name="program">The shader.</param>
    /// <returns>The text, one statement per line.</returns>
    internal static string Disassemble(ShaderProgram program)
    {
        using var text = new StringWriter(CultureInfo.InvariantCulture) { NewLine = "\n" };
        text.WriteLine(string.Create(CultureInfo.InvariantCulture, $"ps_{program.Major}_{(program.Minor == 0 ? "0" : "x")}"));
        foreach (var statement in program.Statements)
        {
            WriteStatement(text, program, in statement);
            text.WriteLine();
        }

        return text.ToString();
    }

    /// <summary>Formats a float so that it reads back as the same value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string FormatFloat(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Formats an integer.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string FormatInt(float value) => ((int)value).ToString(CultureInfo.InvariantCulture);

    /// <summary>Writes one statement.</summary>
    /// <param name="text">The output.</param>
    /// <param name="program">The shader.</param>
    /// <param name="statement">The statement.</param>
    private static void WriteStatement(StringWriter text, ShaderProgram program, in ShaderInstruction statement)
    {
        if (statement.Opcode == ShaderOpcode.Dcl)
        {
            WriteDeclaration(text, program, in statement);
        }
        else if (statement.Opcode is ShaderOpcode.Def or ShaderOpcode.Defi or ShaderOpcode.Defb)
        {
            WriteDefinition(text, in statement);
        }
        else
        {
            WriteInstruction(text, in statement);
        }
    }

    /// <summary>Writes a declaration.</summary>
    /// <param name="text">The output.</param>
    /// <param name="program">The shader.</param>
    /// <param name="statement">The declaration.</param>
    private static void WriteDeclaration(StringWriter text, ShaderProgram program, in ShaderInstruction statement)
    {
        var destination = statement.Destination;
        var suffix = string.Empty;
        if (destination.Type == ShaderRegisterType.Sampler)
        {
            suffix = "_2d";
        }
        else if (destination.Type == ShaderRegisterType.Input && program.Major >= ShaderTokens.ShaderModelThree)
        {
            var usageIndex = (int)statement.Immediate.Y;
            var index = usageIndex == 0 ? string.Empty : usageIndex.ToString(CultureInfo.InvariantCulture);
            suffix = $"_{GetUsageName((int)statement.Immediate.X)}{index}";
        }

        text.Write($"dcl{suffix} {GetRegisterName(destination.Type, destination.Index)}");
        WriteMask(text, destination.Components);
    }

    /// <summary>Writes a constant definition.</summary>
    /// <param name="text">The output.</param>
    /// <param name="statement">The definition.</param>
    private static void WriteDefinition(StringWriter text, in ShaderInstruction statement)
    {
        var destination = statement.Destination;
        var value = statement.Immediate;
        var values = statement.Opcode switch
        {
            ShaderOpcode.Defb => value.X != 0 ? "true" : "false",
            ShaderOpcode.Defi => string.Join(OperandSeparator, FormatInt(value.X), FormatInt(value.Y), FormatInt(value.Z), FormatInt(value.W)),
            _ => string.Join(OperandSeparator, FormatFloat(value.X), FormatFloat(value.Y), FormatFloat(value.Z), FormatFloat(value.W)),
        };

        var name = statement.Opcode switch
        {
            ShaderOpcode.Def => "def",
            ShaderOpcode.Defi => "defi",
            _ => "defb",
        };

        text.Write($"{name} {GetRegisterName(destination.Type, destination.Index)}{OperandSeparator}{values}");
    }

    /// <summary>Writes an executable instruction.</summary>
    /// <param name="text">The output.</param>
    /// <param name="statement">The instruction.</param>
    private static void WriteInstruction(StringWriter text, in ShaderInstruction statement)
    {
        _ = ShaderOpcodeInfo.TryGet((uint)statement.Opcode, out var info);
        if (statement.IsPredicated)
        {
            text.Write(statement.Predicate.Modifier == ShaderSourceModifier.Not ? "(!" : "(");
            WriteSource(text, statement.Predicate);
            text.Write(") ");
        }

        text.Write(GetMnemonic(in statement, in info));
        WriteResultModifiers(text, statement.Modifiers);
        var separator = " ";
        if (info.HasDestination)
        {
            text.Write(separator);
            text.Write(GetRegisterName(statement.Destination.Type, statement.Destination.Index));
            WriteMask(text, statement.Destination.Components);
            separator = OperandSeparator;
        }

        for (var i = 0; i < statement.Sources.Count; i++)
        {
            text.Write(separator);
            WriteSource(text, statement.Sources.Get(i));
            separator = OperandSeparator;
        }
    }

    /// <summary>Writes the suffixes of the destination modifiers.</summary>
    /// <param name="text">The output.</param>
    /// <param name="modifiers">The modifiers.</param>
    private static void WriteResultModifiers(StringWriter text, ShaderDestinationModifiers modifiers)
    {
        var shift = modifiers.Shift == 0 ? string.Empty : GetShiftSuffix(modifiers.Shift);
        var saturate = modifiers.Saturate ? "_sat" : string.Empty;
        var precision = modifiers.PartialPrecision ? "_pp" : string.Empty;
        text.Write($"{shift}{saturate}{precision}");
    }

    /// <summary>Gets the suffix that scales a result by a power of two.</summary>
    /// <param name="shift">The power of two, which is not zero.</param>
    /// <returns>The suffix, such as _x2 or _d2.</returns>
    private static string GetShiftSuffix(int shift) => string.Create(CultureInfo.InvariantCulture, $"{(shift > 0 ? "_x" : "_d")}{1 << Math.Abs(shift)}");

    /// <summary>Gets the mnemonic of an instruction including its comparison or texture load suffix.</summary>
    /// <param name="statement">The instruction.</param>
    /// <param name="info">The description of the opcode.</param>
    /// <returns>The mnemonic.</returns>
    private static string GetMnemonic(in ShaderInstruction statement, in ShaderOpcodeInfo info)
    {
        if (statement.Opcode is ShaderOpcode.Ifc or ShaderOpcode.Breakc or ShaderOpcode.Setp)
        {
            return $"{info.Mnemonic}_{Comparisons[statement.Control]}";
        }

        if (statement.Opcode != ShaderOpcode.Texld)
        {
            return info.Mnemonic;
        }

        if ((statement.Control & ShaderTokens.ProjectControl) != 0)
        {
            return "texldp";
        }

        return (statement.Control & ShaderTokens.BiasControl) != 0 ? "texldb" : "texld";
    }

    /// <summary>Writes a destination write mask, unless it selects every component.</summary>
    /// <param name="text">The output.</param>
    /// <param name="mask">The write mask.</param>
    private static void WriteMask(StringWriter text, byte mask)
    {
        if (mask == ShaderTokens.FullWriteMask)
        {
            return;
        }

        text.Write('.');
        for (var i = 0; i < ShaderTokens.ComponentCount; i++)
        {
            if ((mask & (1 << i)) != 0)
            {
                text.Write(ComponentLetters[i]);
            }
        }
    }

    /// <summary>Writes a source operand with its modifier and swizzle.</summary>
    /// <param name="text">The output.</param>
    /// <param name="operand">The operand.</param>
    private static void WriteSource(StringWriter text, ShaderOperand operand)
    {
        var modifier = operand.Modifier;
        if (modifier is ShaderSourceModifier.Negate or ShaderSourceModifier.BiasNegate or ShaderSourceModifier.SignNegate
            or ShaderSourceModifier.Times2Negate or ShaderSourceModifier.AbsoluteNegate)
        {
            text.Write('-');
        }
        else if (modifier == ShaderSourceModifier.Complement)
        {
            text.Write("1-");
        }

        text.Write(operand.IsRelative ? GetRelativeName(operand) : GetRegisterName(operand.Type, operand.Index));
        text.Write(GetModifierSuffix(modifier));
        WriteSwizzle(text, operand.Components);
    }

    /// <summary>Gets the name of a register that the loop counter addresses.</summary>
    /// <param name="operand">The operand.</param>
    /// <returns>The name, such as c[aL+3].</returns>
    private static string GetRelativeName(ShaderOperand operand)
    {
        var prefix = operand.Type == ShaderRegisterType.Input ? 'v' : 'c';
        var offset = operand.Index == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"+{operand.Index}");
        return $"{prefix}[aL{offset}]";
    }

    /// <summary>Gets the assembly suffix of a source modifier.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <returns>The suffix, which is empty when the modifier has none.</returns>
    private static string GetModifierSuffix(ShaderSourceModifier modifier) => modifier switch
    {
        ShaderSourceModifier.Bias or ShaderSourceModifier.BiasNegate => "_bias",
        ShaderSourceModifier.Sign or ShaderSourceModifier.SignNegate => "_bx2",
        ShaderSourceModifier.Times2 or ShaderSourceModifier.Times2Negate => "_x2",
        ShaderSourceModifier.Absolute or ShaderSourceModifier.AbsoluteNegate => "_abs",
        _ => string.Empty,
    };

    /// <summary>Writes a swizzle in its shortest form, writing nothing for the identity swizzle.</summary>
    /// <param name="text">The output.</param>
    /// <param name="swizzle">The packed swizzle.</param>
    private static void WriteSwizzle(StringWriter text, byte swizzle)
    {
        if (swizzle == ShaderTokens.IdentitySwizzle)
        {
            return;
        }

        Span<char> letters = stackalloc char[ShaderTokens.ComponentCount];
        for (var i = 0; i < ShaderTokens.ComponentCount; i++)
        {
            letters[i] = ComponentLetters[(swizzle >> (i * ShaderTokens.SwizzleComponentBits)) & ShaderTokens.SwizzleComponentMask];
        }

        var last = ShaderTokens.ComponentCount - 1;
        while (last > 0 && letters[last] == letters[last - 1])
        {
            last--;
        }

        text.Write('.');
        text.Write(letters[..(last + 1)]);
    }
}
