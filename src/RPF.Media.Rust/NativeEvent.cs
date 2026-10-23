// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable version-one Event packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEvent
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 560;

    /// <summary>The maximum byte length of the fixed UTF8 diagnostic.</summary>
    internal const int MessageCapacity = 512;

    /// <summary>The ByteSize ABI field.</summary>
    internal uint ByteSize;

    /// <summary>The AbiVersion ABI field.</summary>
    internal uint AbiVersion;

    /// <summary>The SourceGeneration ABI field.</summary>
    internal ulong SourceGeneration;

    /// <summary>The Serial ABI field.</summary>
    internal ulong Serial;

    /// <summary>The Kind ABI field.</summary>
    internal uint Kind;

    /// <summary>The Status ABI field.</summary>
    internal uint Status;

    /// <summary>The Position ABI field.</summary>
    internal long Position;

    /// <summary>The MessageLength ABI field.</summary>
    internal uint MessageLength;

    /// <summary>The Reserved ABI field.</summary>
    internal uint Reserved;

    /// <summary>Bounded UTF8 diagnostics, with explicit byte length.</summary>
    internal unsafe fixed byte Message[MessageCapacity];

    /// <summary>Stores a UTF8 diagnostic and its length.</summary>
    /// <param name="utf8">The bytes; at most <see cref="MessageCapacity"/> are used.</param>
    internal unsafe void SetMessage(ReadOnlySpan<byte> utf8)
    {
        var count = Math.Min(utf8.Length, MessageCapacity);
        fixed (byte* message = Message)
        {
            utf8[..count].CopyTo(new(message, MessageCapacity));
        }

        MessageLength = (uint)count;
    }

    /// <summary>Copies and strictly decodes the bounded native UTF8 diagnostic.</summary>
    /// <returns>The native message without a separately retained pointer.</returns>
    internal readonly unsafe string GetMessage()
    {
        if (MessageLength > MessageCapacity)
        {
            throw new InvalidDataException("The native message exceeds its fixed ABI buffer.");
        }

        fixed (byte* message = Message)
        {
            return new UTF8Encoding(false, true).GetString(new ReadOnlySpan<byte>(message, (int)MessageLength));
        }
    }
}
