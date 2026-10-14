// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Viewport record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeViewport
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Handle field.</summary>
    private ulong _handle;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Width field.</summary>
    private uint _width;

    /// <summary>Stores the native Height field.</summary>
    private uint _height;

    /// <summary>Stores the native Clear field.</summary>
    private NativeColor _clear;

    /// <summary>Stores the native Reserved0 field.</summary>
    private uint _reserved0;

    /// <summary>Stores the native Reserved1 field.</summary>
    private uint _reserved1;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Handle value.</summary>
    internal ulong Handle
    {
        readonly get => _handle;
        set => _handle = value;
    }

    /// <summary>Gets or sets the native Revision value.</summary>
    internal ulong Revision
    {
        readonly get => _revision;
        set => _revision = value;
    }

    /// <summary>Gets or sets the native Width value.</summary>
    internal uint Width
    {
        readonly get => _width;
        set => _width = value;
    }

    /// <summary>Gets or sets the native Height value.</summary>
    internal uint Height
    {
        readonly get => _height;
        set => _height = value;
    }

    /// <summary>Gets or sets the native Clear value.</summary>
    internal NativeColor Clear
    {
        readonly get => _clear;
        set => _clear = value;
    }

    /// <summary>Gets or sets the native Reserved0 value.</summary>
    internal uint Reserved0
    {
        readonly get => _reserved0;
        set => _reserved0 = value;
    }

    /// <summary>Gets or sets the native Reserved1 value.</summary>
    internal uint Reserved1
    {
        readonly get => _reserved1;
        set => _reserved1 = value;
    }
}
