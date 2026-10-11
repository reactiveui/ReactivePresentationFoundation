// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Shell;

/// <summary>Reads and writes a <c>PROPVARIANT</c> in memory: a type, three reserved words and the value, which is a string pointer or a boolean for the values jump lists use.</summary>
internal static unsafe class PropVariantMemory
{
    /// <summary>The bytes to reserve for a value; a <c>PROPVARIANT</c> is 24 bytes on a 64-bit process and 16 on a 32-bit one.</summary>
    internal const int Size = 24;

    /// <summary>The <c>VT_LPWSTR</c> type.</summary>
    internal const ushort StringType = 31;

    /// <summary>The <c>VT_BOOL</c> type.</summary>
    private const ushort BooleanType = 11;

    /// <summary>The boolean value <c>VARIANT_TRUE</c>.</summary>
    private const short VariantTrue = -1;

    /// <summary>The offset of the value after the type and the reserved words.</summary>
    private const int ValueOffset = 8;

    /// <summary>Clears the memory and stores a string, which <c>PropVariantClear</c> frees.</summary>
    /// <param name="variant">The memory, which holds at least <see cref="Size"/> bytes.</param>
    /// <param name="text">The text.</param>
    internal static void WriteString(byte* variant, string text)
    {
        var span = new Span<byte>(variant, Size);
        span.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(span, StringType);
        var pointer = Marshal.StringToCoTaskMemUni(text);
        if (IntPtr.Size == sizeof(long))
        {
            BinaryPrimitives.WriteInt64LittleEndian(span[ValueOffset..], pointer);
            return;
        }

        BinaryPrimitives.WriteInt32LittleEndian(span[ValueOffset..], (int)pointer);
    }

    /// <summary>Clears the memory and stores a boolean.</summary>
    /// <param name="variant">The memory, which holds at least <see cref="Size"/> bytes.</param>
    /// <param name="value">The boolean.</param>
    internal static void WriteBoolean(byte* variant, bool value)
    {
        var span = new Span<byte>(variant, Size);
        span.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(span, BooleanType);
        BinaryPrimitives.WriteInt16LittleEndian(span[ValueOffset..], value ? VariantTrue : (short)0);
    }

    /// <summary>Reads the string a value holds.</summary>
    /// <param name="variant">The memory.</param>
    /// <returns>The string, or null when the value is not a string.</returns>
    internal static string? ReadString(byte* variant)
    {
        var span = new ReadOnlySpan<byte>(variant, Size);
        if (BinaryPrimitives.ReadUInt16LittleEndian(span) != StringType)
        {
            return null;
        }

        var pointer = IntPtr.Size == sizeof(long) ? (nint)BinaryPrimitives.ReadInt64LittleEndian(span[ValueOffset..]) : BinaryPrimitives.ReadInt32LittleEndian(span[ValueOffset..]);
        return Marshal.PtrToStringUni(pointer);
    }
}
