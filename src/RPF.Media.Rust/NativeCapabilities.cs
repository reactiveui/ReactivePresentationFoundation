// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable version-one Capabilities packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeCapabilities
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 40;

    /// <summary>The ByteSize ABI field.</summary>
    internal uint ByteSize;

    /// <summary>The AbiVersion ABI field.</summary>
    internal uint AbiVersion;

    /// <summary>The Flags ABI field.</summary>
    internal ulong Flags;

    /// <summary>The AvformatMajor ABI field.</summary>
    internal uint AvformatMajor;

    /// <summary>The AvcodecMajor ABI field.</summary>
    internal uint AvcodecMajor;

    /// <summary>The AvutilMajor ABI field.</summary>
    internal uint AvutilMajor;

    /// <summary>The SwscaleMajor ABI field.</summary>
    internal uint SwscaleMajor;

    /// <summary>The SwresampleMajor ABI field.</summary>
    internal uint SwresampleMajor;

    /// <summary>The Reserved ABI field.</summary>
    internal uint Reserved;
}
