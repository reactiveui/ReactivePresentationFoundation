// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable version-one Frame packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeFrame
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 96;

    /// <summary>The ByteSize ABI field.</summary>
    internal uint ByteSize;

    /// <summary>The AbiVersion ABI field.</summary>
    internal uint AbiVersion;

    /// <summary>The Lease ABI field.</summary>
    internal ulong Lease;

    /// <summary>The Session ABI field.</summary>
    internal ulong Session;

    /// <summary>The SourceGeneration ABI field.</summary>
    internal ulong SourceGeneration;

    /// <summary>The Sequence ABI field.</summary>
    internal ulong Sequence;

    /// <summary>The Pts ABI field.</summary>
    internal long Pts;

    /// <summary>The Duration ABI field.</summary>
    internal long Duration;

    /// <summary>The Width ABI field.</summary>
    internal uint Width;

    /// <summary>The Height ABI field.</summary>
    internal uint Height;

    /// <summary>The PixelFormat ABI field.</summary>
    internal uint PixelFormat;

    /// <summary>The ColorFlags ABI field.</summary>
    internal uint ColorFlags;

    /// <summary>The Stride ABI field.</summary>
    internal ulong Stride;

    /// <summary>The ByteLength ABI field.</summary>
    internal ulong ByteLength;

    /// <summary>The Pixels ABI field.</summary>
    internal nint Pixels;
}
