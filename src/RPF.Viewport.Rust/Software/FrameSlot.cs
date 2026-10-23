// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>One BGRA image buffer that a frame lease points into. The buffer is pinned so its address stays valid for the lease.</summary>
internal sealed class FrameSlot
{
    /// <summary>Initializes a new instance of the <see cref="FrameSlot"/> class.</summary>
    /// <param name="byteCount">The size of the image in bytes.</param>
    internal FrameSlot(int byteCount) => Pixels = GC.AllocateArray<byte>(byteCount, pinned: true);

    /// <summary>Gets the pinned BGRA pixels.</summary>
    internal byte[] Pixels { get; }

    /// <summary>Gets or sets a value indicating whether a frame is using this slot.</summary>
    internal bool Busy { get; set; }

    /// <summary>Gets the address of the first pixel.</summary>
    internal ulong Address => (ulong)Marshal.UnsafeAddrOfPinnedArrayElement(Pixels, 0);
}
