// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace RPF.Platform.Guard;

/// <summary>
/// Reads method bodies for calls that load native libraries, look up their exports or marshal function pointers.
/// Library names are not checked, because a name is often computed at run time, so every such call counts.
/// </summary>
internal static class NativeInteropCallScanner
{
    /// <summary>The first byte of every two-byte opcode.</summary>
    private const byte TwoByteOpCodePrefix = 0xFE;

    /// <summary>The key of a two-byte opcode before its second byte is added.</summary>
    private const int TwoByteOpCodeKeyBase = 0xFE00;

    /// <summary>The mask that keeps the low byte of a value.</summary>
    private const int LowByteMask = 0xFF;

    /// <summary>The byte length of a two-byte opcode.</summary>
    private const int TwoByteOpCodeLength = 2;

    /// <summary>The byte length of a one-byte operand.</summary>
    private const int ByteLength = 1;

    /// <summary>The byte length of a 16-bit operand.</summary>
    private const int Int16Length = 2;

    /// <summary>The byte length of a 32-bit operand, a metadata token or a switch target.</summary>
    private const int Int32Length = 4;

    /// <summary>The byte length of a 64-bit operand.</summary>
    private const int Int64Length = 8;

    /// <summary>The opcodes keyed by their first byte, or by TwoByteOpCodeKeyBase plus their second byte.</summary>
    private static readonly Dictionary<short, OpCode> OpCodesByKey = IndexOpCodes();

    /// <summary>Reports whether a member body calls a native library loader, export lookup or function-pointer marshaller.</summary>
    /// <param name="member">The method or constructor to inspect.</param>
    /// <returns>true when the body makes such a call.</returns>
    internal static bool CallsNativeInterop(MethodBase member)
    {
        var il = member.GetMethodBody()?.GetILAsByteArray();
        if (il is null)
        {
            return false;
        }

        var typeArguments = member.DeclaringType is { IsGenericType: true } owner ? owner.GetGenericArguments() : null;
        var methodArguments = member.IsGenericMethodDefinition ? member.GetGenericArguments() : null;
        var offset = 0;
        while (offset < il.Length)
        {
            var instruction = ReadOpCode(il, ref offset);
            if (HasMethodOperand(instruction))
            {
                var token = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(offset));
                var target = member.Module.ResolveMethod(token, typeArguments, methodArguments);
                if (target is not null && IsNativeInteropTarget(target))
                {
                    return true;
                }
            }

            offset += OperandSize(instruction, il, offset);
        }

        return false;
    }

    /// <summary>Indexes every opcode the runtime defines by the key that ReadOpCode computes.</summary>
    /// <returns>The opcodes by key.</returns>
    private static Dictionary<short, OpCode> IndexOpCodes()
    {
        var index = new Dictionary<short, OpCode>();
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType != typeof(OpCode))
            {
                continue;
            }

            var instruction = (OpCode)field.GetValue(null)!;
            var key = instruction.Size == ByteLength
                ? instruction.Value
                : unchecked((short)(TwoByteOpCodeKeyBase | (instruction.Value & LowByteMask)));
            index[key] = instruction;
        }

        return index;
    }

    /// <summary>Reads the opcode at an offset and advances the offset past it.</summary>
    /// <param name="il">The intermediate language bytes.</param>
    /// <param name="offset">The offset of the opcode, advanced to the operand.</param>
    /// <returns>The opcode.</returns>
    private static OpCode ReadOpCode(byte[] il, ref int offset)
    {
        short key = il[offset];
        if (key == TwoByteOpCodePrefix)
        {
            key = unchecked((short)(TwoByteOpCodeKeyBase | il[offset + ByteLength]));
            offset += TwoByteOpCodeLength;
        }
        else
        {
            offset += ByteLength;
        }

        return OpCodesByKey[key];
    }

    /// <summary>Returns the byte length of an opcode's operand, which starts at the given offset.</summary>
    /// <param name="instruction">The opcode.</param>
    /// <param name="il">The intermediate language bytes.</param>
    /// <param name="offset">The offset of the operand.</param>
    /// <returns>The operand length in bytes.</returns>
    private static int OperandSize(OpCode instruction, byte[] il, int offset) => instruction.OperandType switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => ByteLength,
        OperandType.InlineVar => Int16Length,
        OperandType.InlineI8 or OperandType.InlineR => Int64Length,
        OperandType.InlineSwitch => Int32Length + (Int32Length * BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(offset))),
        _ => Int32Length,
    };

    /// <summary>Checks whether an opcode takes a method token as its operand.</summary>
    /// <param name="instruction">The opcode.</param>
    /// <returns>true for calls, object construction, function-pointer loads and jumps to a method.</returns>
    private static bool HasMethodOperand(OpCode instruction) =>
        instruction == OpCodes.Call
        || instruction == OpCodes.Callvirt
        || instruction == OpCodes.Newobj
        || instruction == OpCodes.Ldftn
        || instruction == OpCodes.Ldvirtftn
        || instruction == OpCodes.Jmp;

    /// <summary>Checks whether a resolved call target is a native library loader or marshaller.</summary>
    /// <param name="target">The method the call resolves to.</param>
    /// <returns>true for NativeLibrary loads and export lookups, and Marshal function-pointer conversions.</returns>
    private static bool IsNativeInteropTarget(MethodBase target)
    {
        var owner = target.DeclaringType;
        var name = target.Name;
        return (owner == typeof(NativeLibrary) && name is "Load" or "TryLoad" or "GetExport" or "TryGetExport")
            || (owner == typeof(Marshal) && name is "GetDelegateForFunctionPointer" or "GetFunctionPointerForDelegate");
    }
}
