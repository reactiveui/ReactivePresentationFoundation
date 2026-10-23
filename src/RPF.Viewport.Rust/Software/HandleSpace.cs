// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Mints generational handles: kind in the top four bits, the context epoch next, then a counter.</summary>
internal sealed class HandleSpace
{
    /// <summary>The bit position of the kind.</summary>
    private const int KindShift = 60;

    /// <summary>The bit position of the epoch.</summary>
    private const int EpochShift = 44;

    /// <summary>The mask for the sixteen epoch bits.</summary>
    private const ulong EpochMask = 0xFFFF;

    /// <summary>The first counter value that no longer fits below the epoch.</summary>
    private const ulong CounterLimit = 1UL << EpochShift;

    /// <summary>The largest epoch that fits in sixteen bits.</summary>
    private const uint MaximumEpoch = ushort.MaxValue;

    /// <summary>The epoch handed to the next context; contexts never share one.</summary>
    private static uint _nextEpoch = 1;

    /// <summary>The next counter value.</summary>
    private ulong _next = 1;

    /// <summary>Initializes a new instance of the <see cref="HandleSpace"/> class with a fresh epoch.</summary>
    internal HandleSpace()
    {
        var epoch = Interlocked.Increment(ref _nextEpoch) - 1;
        ViewportStatusException.Require(epoch <= MaximumEpoch, ViewportStatus.InternalError);
        Epoch = (ushort)epoch;
    }

    /// <summary>Gets the epoch that distinguishes this context's handles from every other context's.</summary>
    internal ushort Epoch { get; }

    /// <summary>Reads the kind of a handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The kind bits.</returns>
    internal static byte KindOf(ulong handle) => (byte)(handle >> KindShift);

    /// <summary>Mints a handle of one kind.</summary>
    /// <param name="kind">The kind: 1 mesh, 2 material, 3 texture, 4 viewport, 5 frame.</param>
    /// <returns>The new handle.</returns>
    internal ulong Mint(byte kind)
    {
        ViewportStatusException.Require(_next < CounterLimit, ViewportStatus.InternalError);
        var counter = _next;
        _next = counter + 1;
        return ((ulong)kind << KindShift) | ((ulong)Epoch << EpochShift) | counter;
    }

    /// <summary>Checks that a handle has the expected kind and belongs to this context.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="kind">The expected kind.</param>
    /// <returns>Whether the handle is acceptable.</returns>
    internal bool Accepts(ulong handle, byte kind) => handle >> KindShift == kind && ((handle >> EpochShift) & EpochMask) == Epoch;
}
