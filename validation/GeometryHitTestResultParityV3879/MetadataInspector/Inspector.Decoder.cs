// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text.Json.Nodes;

namespace GeometryHitTestResultParity.MetadataInspector;

/// <summary>Reads exact metadata and symbolic IL without loading inspected assemblies.</summary>
internal static partial class Inspector
{
    /// <summary>Decodes and normalizes a complete IL byte array.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="il">The IL bytes.</param>
    /// <param name="provider">The type provider.</param>
    /// <returns>The exact normalized instructions.</returns>
    private static JsonArray Decode(MetadataReader reader, byte[] il, TypeProvider provider)
    {
        var result = new JsonArray();
        var offset = 0;
        while (offset < il.Length)
        {
            var value = ReadOpCode(il, ref offset);
            if (!OpCodesByValue.TryGetValue(value, out var operation))
            {
                throw new BadImageFormatException($"Unknown IL opcode 0x{value:x4}.");
            }

            var operand = ReadOperand(reader, provider, operation.OperandType, il, ref offset);
            var instruction = NormalizeInstruction(operation, operand);
            if (instruction != "nop")
            {
                result.Add(instruction);
            }
        }

        return result;
    }

    /// <summary>Reads a one-byte or prefixed opcode value.</summary>
    /// <param name="il">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The opcode value.</returns>
    private static ushort ReadOpCode(byte[] il, ref int offset)
    {
        Require(il, offset, 1);
        ushort value = il[offset];
        offset++;
        if (value != 0xfe)
        {
            return value;
        }

        Require(il, offset, 1);
        var suffix = il[offset];
        offset++;
        return (ushort)(0xfe00 | suffix);
    }

    /// <summary>Reads and resolves one opcode operand.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="operandType">The operand type.</param>
    /// <param name="il">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The normalized operand.</returns>
    private static string? ReadOperand(
        MetadataReader reader,
        TypeProvider provider,
        OperandType operandType,
        byte[] il,
        ref int offset)
    {
        return operandType switch
        {
            OperandType.InlineNone => null,
            OperandType.ShortInlineI => ReadSByte(il, ref offset),
            OperandType.InlineI => ReadInt32(il, ref offset).ToString(CultureInfo.InvariantCulture),
            OperandType.InlineI8 => ReadInt64(il, ref offset),
            OperandType.ShortInlineR => ReadSingle(il, ref offset),
            OperandType.InlineR => ReadDouble(il, ref offset),
            OperandType.ShortInlineVar => ReadByte(il, ref offset),
            OperandType.InlineVar => ReadUInt16(il, ref offset),
            OperandType.ShortInlineBrTarget => ReadShortBranch(il, ref offset),
            OperandType.InlineBrTarget => ReadBranch(il, ref offset),
            OperandType.InlineSwitch => ReadSwitch(il, ref offset),
            OperandType.InlineString => ReadUserString(reader, il, ref offset),
            OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineType or
                OperandType.InlineTok or OperandType.InlineSig => ReadEntity(reader, provider, il, ref offset),
            _ => throw new BadImageFormatException($"Unsupported IL operand type: {operandType}"),
        };
    }

    /// <summary>Normalizes opcode aliases and appends a resolved operand.</summary>
    /// <param name="operation">The opcode.</param>
    /// <param name="operand">The operand.</param>
    /// <returns>The normalized instruction.</returns>
    private static string NormalizeInstruction(OpCode operation, string? operand)
    {
        var name = operation.Name ?? throw new BadImageFormatException("Opcode has no name.");
        return name switch
        {
            "ldarg.0" => LoadArgumentZero,
            "ldarg.1" => LoadArgumentOne,
            "ldarg.2" => "ldarg:2",
            "ldarg.3" => "ldarg:3",
            "ldarg.s" or "ldarg" => $"ldarg:{operand}",
            "ldarga.s" or "ldarga" => $"ldarga:{operand}",
            "starg.s" or "starg" => $"starg:{operand}",
            "br.s" or "br" => $"br:{operand}",
            "brtrue.s" or "brtrue" => $"brtrue:{operand}",
            "brfalse.s" or "brfalse" => $"brfalse:{operand}",
            _ => operand is null ? name : $"{name}:{operand}",
        };
    }

    /// <summary>Reads a signed byte operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The formatted value.</returns>
    private static string ReadSByte(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, 1);
        var value = unchecked((sbyte)bytes[offset]);
        offset++;
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads an unsigned byte operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The formatted value.</returns>
    private static string ReadByte(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, 1);
        var value = bytes[offset];
        offset++;
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a two-byte variable operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The formatted value.</returns>
    private static string ReadUInt16(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, sizeof(ushort));
        var value = BitConverter.ToUInt16(bytes, offset);
        offset += sizeof(ushort);
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a four-byte integer.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The integer value.</returns>
    private static int ReadInt32(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, sizeof(int));
        var value = BitConverter.ToInt32(bytes, offset);
        offset += sizeof(int);
        return value;
    }

    /// <summary>Reads an eight-byte integer operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The formatted value.</returns>
    private static string ReadInt64(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, sizeof(long));
        var value = BitConverter.ToInt64(bytes, offset);
        offset += sizeof(long);
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a single-precision operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The round-trip formatted value.</returns>
    private static string ReadSingle(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, sizeof(float));
        var value = BitConverter.ToSingle(bytes, offset);
        offset += sizeof(float);
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a double-precision operand.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The round-trip formatted value.</returns>
    private static string ReadDouble(byte[] bytes, ref int offset)
    {
        Require(bytes, offset, sizeof(double));
        var value = BitConverter.ToDouble(bytes, offset);
        offset += sizeof(double);
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a short branch target.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The absolute target offset.</returns>
    private static string ReadShortBranch(byte[] bytes, ref int offset)
    {
        var delta = int.Parse(ReadSByte(bytes, ref offset), CultureInfo.InvariantCulture);
        return (offset + delta).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a long branch target.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The absolute target offset.</returns>
    private static string ReadBranch(byte[] bytes, ref int offset)
    {
        var delta = ReadInt32(bytes, ref offset);
        return (offset + delta).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a switch target table.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The absolute target offsets.</returns>
    private static string ReadSwitch(byte[] bytes, ref int offset)
    {
        var count = ReadInt32(bytes, ref offset);
        if (count < 0)
        {
            throw new BadImageFormatException("Negative switch target count.");
        }

        Require(bytes, offset, checked(count * sizeof(int)));
        var baseOffset = offset + (count * sizeof(int));
        var targets = new string[count];
        for (var index = 0; index < targets.Length; index++)
        {
            targets[index] = (baseOffset + ReadInt32(bytes, ref offset)).ToString(CultureInfo.InvariantCulture);
        }

        return string.Join(',', targets);
    }

    /// <summary>Reads a user-string operand.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The resolved string.</returns>
    private static string ReadUserString(MetadataReader reader, byte[] bytes, ref int offset)
    {
        var token = ReadInt32(bytes, ref offset) & 0x00ffffff;
        return $"str:{reader.GetUserString(MetadataTokens.UserStringHandle(token))}";
    }

    /// <summary>Reads and resolves an entity-token operand.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The current offset.</param>
    /// <returns>The resolved entity.</returns>
    private static string ReadEntity(
        MetadataReader reader,
        TypeProvider provider,
        byte[] bytes,
        ref int offset)
    {
        var handle = MetadataTokens.EntityHandle(ReadInt32(bytes, ref offset));
        return Entity(reader, provider, handle);
    }

    /// <summary>Resolves an IL entity handle.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="handle">The entity handle.</param>
    /// <returns>The normalized symbol.</returns>
    private static string Entity(MetadataReader reader, TypeProvider provider, EntityHandle handle)
    {
        return handle.Kind switch
        {
            HandleKind.TypeDefinition or HandleKind.TypeReference or HandleKind.TypeSpecification
                => $"type:{provider.GetTypeName(handle)}",
            HandleKind.FieldDefinition => FieldEntity(reader, provider, (FieldDefinitionHandle)handle),
            HandleKind.MethodDefinition => MethodEntity(reader, provider, (MethodDefinitionHandle)handle),
            HandleKind.MemberReference => MemberEntity(reader, provider, (MemberReferenceHandle)handle),
            HandleKind.MethodSpecification => MethodSpecificationEntity(
                reader,
                provider,
                (MethodSpecificationHandle)handle),
            HandleKind.StandaloneSignature => StandaloneEntity(reader, (StandaloneSignatureHandle)handle),
            _ => throw new BadImageFormatException($"Unsupported IL entity handle: {handle.Kind}"),
        };
    }

    /// <summary>Resolves a field definition.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="handle">The field handle.</param>
    /// <returns>The normalized field symbol.</returns>
    private static string FieldEntity(
        MetadataReader reader,
        TypeProvider provider,
        FieldDefinitionHandle handle)
    {
        var field = reader.GetFieldDefinition(handle);
        var owner = FullName(reader, field.GetDeclaringType());
        return $"field:{owner}::{reader.GetString(field.Name)}:{field.DecodeSignature(provider, null)}";
    }

    /// <summary>Resolves a method definition.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="handle">The method handle.</param>
    /// <returns>The normalized method symbol.</returns>
    private static string MethodEntity(
        MetadataReader reader,
        TypeProvider provider,
        MethodDefinitionHandle handle)
    {
        var method = reader.GetMethodDefinition(handle);
        var owner = FullName(reader, method.GetDeclaringType());
        return $"method:{owner}::{reader.GetString(method.Name)}{FormatSignature(method.DecodeSignature(provider, null))}";
    }

    /// <summary>Resolves a member reference.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="handle">The member-reference handle.</param>
    /// <returns>The normalized member symbol.</returns>
    private static string MemberEntity(
        MetadataReader reader,
        TypeProvider provider,
        MemberReferenceHandle handle)
    {
        var member = reader.GetMemberReference(handle);
        var owner = provider.GetTypeName(member.Parent);
        var name = reader.GetString(member.Name);
        return member.GetKind() == MemberReferenceKind.Field
            ? $"field:{owner}::{name}:{member.DecodeFieldSignature(provider, null)}"
            : $"method:{owner}::{name}{FormatSignature(member.DecodeMethodSignature(provider, null))}";
    }

    /// <summary>Resolves a generic method specification.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="handle">The method-specification handle.</param>
    /// <returns>The normalized method symbol.</returns>
    private static string MethodSpecificationEntity(
        MetadataReader reader,
        TypeProvider provider,
        MethodSpecificationHandle handle)
    {
        var method = reader.GetMethodSpecification(handle).Method;
        return $"methodspec:{Entity(reader, provider, method)}";
    }

    /// <summary>Resolves a standalone signature.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="handle">The signature handle.</param>
    /// <returns>The normalized signature blob.</returns>
    private static string StandaloneEntity(MetadataReader reader, StandaloneSignatureHandle handle)
    {
        var signature = reader.GetStandaloneSignature(handle).Signature;
        return $"standalone:{Convert.ToHexStringLower(reader.GetBlobBytes(signature))}";
    }

    /// <summary>Formats one method signature.</summary>
    /// <param name="signature">The decoded signature.</param>
    /// <returns>The normalized signature.</returns>
    private static string FormatSignature(MethodSignature<string> signature)
    {
        return $"({Join(signature.ParameterTypes)})->{signature.ReturnType}";
    }

    /// <summary>Requires an available IL byte range.</summary>
    /// <param name="bytes">The IL bytes.</param>
    /// <param name="offset">The start offset.</param>
    /// <param name="count">The required byte count.</param>
    private static void Require(byte[] bytes, int offset, int count)
    {
        var boundedCount = Math.Clamp(count, 0, bytes.Length);
        switch (count < 0 || count > bytes.Length || (uint)offset > (uint)(bytes.Length - boundedCount))
        {
            case true:
                throw new BadImageFormatException("Truncated IL operand.");
        }
    }
}
