// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable version-one Command packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeCommand
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 64;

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

    /// <summary>The Reserved ABI field.</summary>
    internal uint Reserved;

    /// <summary>The Position ABI field.</summary>
    internal long Position;

    /// <summary>The Value ABI field.</summary>
    internal double Value;

    /// <summary>The Aux ABI field.</summary>
    internal double Aux;

    /// <summary>The Flag ABI field.</summary>
    internal uint Flag;

    /// <summary>The Padding ABI field.</summary>
    internal uint Padding;
}
