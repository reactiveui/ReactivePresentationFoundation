// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>Mirrors the C <c>struct msghdr</c> in its documented field order.</summary>
/// <remarks>Natural sequential alignment reproduces the padding after the 32-bit fields on 32-bit and 64-bit targets.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal record struct MessageHeader
{
    /// <summary>Gets or sets the optional address, unused on a connected socket.</summary>
    internal nint Name { get; set; }

    /// <summary>Gets or sets the address length.</summary>
    internal uint NameLength { get; set; }

    /// <summary>Gets or sets the address of the scatter or gather array.</summary>
    internal nint Vectors { get; set; }

    /// <summary>Gets or sets the number of vectors.</summary>
    internal nuint VectorCount { get; set; }

    /// <summary>Gets or sets the address of the ancillary data buffer.</summary>
    internal nint Control { get; set; }

    /// <summary>Gets or sets the ancillary data length.</summary>
    internal nuint ControlLength { get; set; }

    /// <summary>Gets or sets the flags the kernel sets on receive.</summary>
    internal int Flags { get; set; }
}
