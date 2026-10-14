// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Lights record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeLights
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Viewport field.</summary>
    private ulong _viewport;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Lights field.</summary>
    private ulong _lights;

    /// <summary>Stores the native Count field.</summary>
    private uint _count;

    /// <summary>Stores the native Stride field.</summary>
    private uint _stride;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Viewport value.</summary>
    internal ulong Viewport
    {
        readonly get => _viewport;
        set => _viewport = value;
    }

    /// <summary>Gets or sets the native Revision value.</summary>
    internal ulong Revision
    {
        readonly get => _revision;
        set => _revision = value;
    }

    /// <summary>Gets or sets the native Lights value.</summary>
    internal ulong Lights
    {
        readonly get => _lights;
        set => _lights = value;
    }

    /// <summary>Gets or sets the native Count value.</summary>
    internal uint Count
    {
        readonly get => _count;
        set => _count = value;
    }

    /// <summary>Gets or sets the native Stride value.</summary>
    internal uint Stride
    {
        readonly get => _stride;
        set => _stride = value;
    }
}
