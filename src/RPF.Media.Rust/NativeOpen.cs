// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable version-one Open packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeOpen
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 72;

    /// <summary>The ByteSize ABI field.</summary>
    internal uint ByteSize;

    /// <summary>The AbiVersion ABI field.</summary>
    internal uint AbiVersion;

    /// <summary>The SourceGeneration ABI field.</summary>
    internal ulong SourceGeneration;

    /// <summary>The Source ABI field.</summary>
    internal nint Source;

    /// <summary>The SourceLength ABI field.</summary>
    internal ulong SourceLength;

    /// <summary>The DesiredState ABI field.</summary>
    internal uint DesiredState;

    /// <summary>The Scrubbing ABI field.</summary>
    internal uint Scrubbing;

    /// <summary>The Rate ABI field.</summary>
    internal double Rate;

    /// <summary>The Volume ABI field.</summary>
    internal double Volume;

    /// <summary>The Balance ABI field.</summary>
    internal double Balance;

    /// <summary>The Muted ABI field.</summary>
    internal uint Muted;

    /// <summary>The Reserved ABI field.</summary>
    internal uint Reserved;
}
