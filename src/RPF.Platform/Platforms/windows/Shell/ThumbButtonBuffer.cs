// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Platform.Windows.Shell;

/// <summary>
/// An array of <c>THUMBBUTTON</c> structures in the layout the taskbar reads: a mask, an identifier and a bitmap index, an icon handle, a tooltip of 260
/// characters and the flags, each aligned as a C compiler aligns it.
/// </summary>
internal sealed class ThumbButtonBuffer
{
    /// <summary>The number of characters in the tooltip, including the terminating character.</summary>
    internal const int TooltipLength = 260;

    /// <summary>The size of a 32-bit field.</summary>
    private const int WordSize = 4;

    /// <summary>The offset of the identifier.</summary>
    private const int IdOffset = WordSize;

    /// <summary>The offset of the bitmap index, after the mask and the identifier.</summary>
    private const int BitmapOffset = IdOffset + WordSize;

    /// <summary>The number of bytes before the icon handle if it needs no padding.</summary>
    private const int BeforeIcon = BitmapOffset + WordSize;

    /// <summary>The size of the tooltip in bytes.</summary>
    private const int TooltipBytes = TooltipLength * sizeof(char);

    /// <summary>The offset of the icon handle, which is aligned to the size of a pointer.</summary>
    private static readonly int IconOffset = Align(BeforeIcon, IntPtr.Size);

    /// <summary>The offset of the tooltip, right after the icon handle.</summary>
    private static readonly int TooltipOffset = IconOffset + IntPtr.Size;

    /// <summary>The offset of the flags, right after the tooltip.</summary>
    private static readonly int FlagsOffset = TooltipOffset + TooltipBytes;

    /// <summary>The bytes of the buttons.</summary>
    private readonly byte[] _bytes;

    /// <summary>Initializes a new instance of the <see cref="ThumbButtonBuffer"/> class with all fields zero.</summary>
    /// <param name="count">The number of buttons.</param>
    internal ThumbButtonBuffer(int count)
    {
        Count = count;
        _bytes = new byte[count * Size];
    }

    /// <summary>Gets the size of one structure in bytes, which is padded to the alignment of a pointer.</summary>
    internal static int Size { get; } = Align(FlagsOffset + WordSize, IntPtr.Size);

    /// <summary>Gets the number of buttons.</summary>
    internal int Count { get; }

    /// <summary>Gets the bytes of all buttons, to pin and hand to the taskbar.</summary>
    internal byte[] Bytes => _bytes;

    /// <summary>Sets the button fields that the taskbar reads, and clears the rest.</summary>
    /// <param name="index">The index of the button.</param>
    /// <param name="mask">Which fields hold a value (<c>THB_*</c>).</param>
    /// <param name="flags">The state of the button (<c>THBF_*</c>).</param>
    internal void Set(int index, uint mask, uint flags)
    {
        var span = _bytes.AsSpan(index * Size, Size);
        span.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(span, mask);
        BinaryPrimitives.WriteUInt32LittleEndian(span[IdOffset..], (uint)index);
        BinaryPrimitives.WriteUInt32LittleEndian(span[FlagsOffset..], flags);
    }

    /// <summary>Sets the icon of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <param name="icon">The icon handle.</param>
    internal void SetIcon(int index, nint icon)
    {
        var span = _bytes.AsSpan((index * Size) + IconOffset, IntPtr.Size);
        if (IntPtr.Size == sizeof(long))
        {
            BinaryPrimitives.WriteInt64LittleEndian(span, icon);
            return;
        }

        BinaryPrimitives.WriteInt32LittleEndian(span, (int)icon);
    }

    /// <summary>Sets the tooltip of a button; text beyond the capacity is cut off.</summary>
    /// <param name="index">The index of the button.</param>
    /// <param name="text">The text.</param>
    internal void SetTooltip(int index, string text)
    {
        var length = Math.Min(text.Length, TooltipLength - 1);
        for (var i = 0; i < length; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(_bytes.AsSpan((index * Size) + TooltipOffset + (i * sizeof(char)), sizeof(char)), text[i]);
        }
    }

    /// <summary>Reads the mask of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <returns>The mask.</returns>
    internal uint MaskOf(int index) => BinaryPrimitives.ReadUInt32LittleEndian(_bytes.AsSpan(index * Size, WordSize));

    /// <summary>Reads the identifier of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <returns>The identifier.</returns>
    internal uint IdOf(int index) => BinaryPrimitives.ReadUInt32LittleEndian(_bytes.AsSpan((index * Size) + IdOffset, WordSize));

    /// <summary>Reads the flags of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <returns>The flags.</returns>
    internal uint FlagsOf(int index) => BinaryPrimitives.ReadUInt32LittleEndian(_bytes.AsSpan((index * Size) + FlagsOffset, WordSize));

    /// <summary>Reads the icon of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <returns>The icon handle.</returns>
    internal nint IconOf(int index)
    {
        var span = _bytes.AsSpan((index * Size) + IconOffset, IntPtr.Size);
        return IntPtr.Size == sizeof(long) ? (nint)BinaryPrimitives.ReadInt64LittleEndian(span) : BinaryPrimitives.ReadInt32LittleEndian(span);
    }

    /// <summary>Reads the tooltip of a button.</summary>
    /// <param name="index">The index of the button.</param>
    /// <returns>The tooltip up to its terminating character.</returns>
    internal string TooltipOf(int index)
    {
        var chars = new char[TooltipLength];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = (char)BinaryPrimitives.ReadUInt16LittleEndian(_bytes.AsSpan((index * Size) + TooltipOffset + (i * sizeof(char)), sizeof(char)));
        }

        var end = Array.IndexOf(chars, '\0');
        return new(chars, 0, end < 0 ? chars.Length : end);
    }

    /// <summary>Rounds a size up to a multiple of an alignment.</summary>
    /// <param name="value">The size.</param>
    /// <param name="alignment">The alignment, a power of two.</param>
    /// <returns>The rounded size.</returns>
    private static int Align(int value, int alignment) => (value + alignment - 1) & ~(alignment - 1);
}
