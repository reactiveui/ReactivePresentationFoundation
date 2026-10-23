// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>Builds lifecycle event packets.</summary>
internal static class MediaEvents
{
    /// <summary>The bits that identify a UTF-8 continuation byte.</summary>
    private const byte ContinuationMask = 0xC0;

    /// <summary>The value of those bits in a continuation byte.</summary>
    private const byte Continuation = 0x80;

    /// <summary>Creates an event packet.</summary>
    /// <param name="generation">The source generation.</param>
    /// <param name="serial">The command serial the event answers, or zero.</param>
    /// <param name="kind">The event kind.</param>
    /// <param name="status">The status code.</param>
    /// <param name="position">The playback position in ticks.</param>
    /// <param name="message">The diagnostic message; truncated to the packet capacity.</param>
    /// <returns>The packet.</returns>
    internal static NativeEvent Create(ulong generation, ulong serial, uint kind, uint status, long position, string message)
    {
        var item = new NativeEvent
        {
            ByteSize = NativeEvent.PacketBytes,
            AbiVersion = NativeMethods.AbiVersion,
            SourceGeneration = generation,
            Serial = serial,
            Kind = kind,
            Status = status,
            Position = position,
        };
        var bytes = Encoding.UTF8.GetBytes(message);
        var count = Math.Min(bytes.Length, NativeEvent.MessageCapacity);

        // Do not cut a multi-byte character in half.
        while (count > 0 && count < bytes.Length && (bytes[count] & ContinuationMask) == Continuation)
        {
            count--;
        }

        item.SetMessage(bytes.AsSpan(0, count));
        return item;
    }
}
