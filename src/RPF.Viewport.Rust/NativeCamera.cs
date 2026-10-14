// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Camera record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeCamera
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Viewport field.</summary>
    private ulong _viewport;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native View field.</summary>
    private NativeMatrix _view;

    /// <summary>Stores the native Projection field.</summary>
    private NativeMatrix _projection;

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

    /// <summary>Gets or sets the native View value.</summary>
    internal NativeMatrix View
    {
        readonly get => _view;
        set => _view = value;
    }

    /// <summary>Gets or sets the native Projection value.</summary>
    internal NativeMatrix Projection
    {
        readonly get => _projection;
        set => _projection = value;
    }
}
