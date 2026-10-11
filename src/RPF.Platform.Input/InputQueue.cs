// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Input;

/// <summary>Holds ordered input packets until the host drains them, coalescing adjacent wheel deltas.</summary>
/// <remarks>Overflow discards pending input and reports one error to the next reader, as the host contract requires.</remarks>
internal sealed class InputQueue
{
    /// <summary>The most packets held before overflow.</summary>
    internal const int Capacity = 4096;

    /// <summary>The result of reading after an overflow.</summary>
    internal const int OverflowStatus = -3;

    /// <summary>Holds the pending packets as a ring.</summary>
    private readonly InputPacket[] _ring = new InputPacket[Capacity];

    /// <summary>The index of the oldest packet.</summary>
    private int _head;

    /// <summary>Whether input was discarded since the last read.</summary>
    private bool _overflow;

    /// <summary>Whether newly received native input is discarded.</summary>
    private bool _suppressed;

    /// <summary>Gets the number of pending packets.</summary>
    internal int Count { get; private set; }

    /// <summary>Gets whether newly received native input is discarded.</summary>
    internal bool IsSuppressed => _suppressed;

    /// <summary>Changes whether input is admitted and discards pending packets when suppression begins.</summary>
    /// <param name="suppressed">Whether input should be discarded.</param>
    internal void SetSuppressed(bool suppressed)
    {
        if (suppressed && !_suppressed)
        {
            Count = 0;
            _head = 0;
        }

        _suppressed = suppressed;
    }

    /// <summary>Adds a packet.</summary>
    /// <param name="packet">The packet.</param>
    internal void Push(InputPacket packet)
    {
        if (_overflow || _suppressed)
        {
            return;
        }

        if (packet.Category == InputPacket.WheelCategory && TryMergeWheel(packet))
        {
            return;
        }

        if (Count == Capacity)
        {
            Count = 0;
            _head = 0;
            _overflow = true;
            return;
        }

        _ring[(_head + Count) % Capacity] = packet;
        Count++;
    }

    /// <summary>Removes the oldest packet.</summary>
    /// <param name="packet">The packet.</param>
    /// <returns>One when a packet was returned, zero when empty, or the overflow status.</returns>
    internal int TryDequeue(out InputPacket packet)
    {
        if (_overflow)
        {
            _overflow = false;
            packet = default;
            return OverflowStatus;
        }

        if (Count == 0)
        {
            packet = default;
            return 0;
        }

        packet = _ring[_head];
        _head = (_head + 1) % Capacity;
        Count--;
        return 1;
    }

    /// <summary>Adds two deltas without overflowing.</summary>
    /// <param name="left">The first delta.</param>
    /// <param name="right">The second delta.</param>
    /// <returns>The clamped sum.</returns>
    private static int SaturatingAdd(int left, int right) => (int)Math.Clamp((long)left + right, int.MinValue, int.MaxValue);

    /// <summary>Compares positions bit for bit, because merged wheel deltas must come from the identical point.</summary>
    /// <param name="left">The first packet.</param>
    /// <param name="right">The second packet.</param>
    /// <returns>Whether both coordinates are identical.</returns>
    private static bool SamePosition(InputPacket left, InputPacket right) =>
        BitConverter.SingleToInt32Bits(left.X) == BitConverter.SingleToInt32Bits(right.X) &&
        BitConverter.SingleToInt32Bits(left.Y) == BitConverter.SingleToInt32Bits(right.Y);

    /// <summary>Merges a wheel packet into the newest one when both share position and modifiers.</summary>
    /// <param name="packet">The new wheel packet.</param>
    /// <returns>Whether the packet was merged.</returns>
    private bool TryMergeWheel(InputPacket packet)
    {
        if (Count == 0)
        {
            return false;
        }

        ref var last = ref _ring[(_head + Count - 1) % Capacity];
        if (last.Category != InputPacket.WheelCategory || !SamePosition(last, packet) || last.Modifiers != packet.Modifiers)
        {
            return false;
        }

        last.Horizontal = SaturatingAdd(last.Horizontal, packet.Horizontal);
        last.Vertical = SaturatingAdd(last.Vertical, packet.Vertical);
        return true;
    }
}
