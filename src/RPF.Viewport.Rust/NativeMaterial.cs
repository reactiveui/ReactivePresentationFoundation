// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Material record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeMaterial
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Handle field.</summary>
    private ulong _handle;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Layers field.</summary>
    private ulong _layers;

    /// <summary>Stores the native LayerCount field.</summary>
    private uint _layerCount;

    /// <summary>Stores the native LayerStride field.</summary>
    private uint _layerStride;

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

    /// <summary>Gets or sets the native Layers value.</summary>
    internal ulong Layers
    {
        readonly get => _layers;
        set => _layers = value;
    }

    /// <summary>Gets or sets the native LayerCount value.</summary>
    internal uint LayerCount
    {
        readonly get => _layerCount;
        set => _layerCount = value;
    }

    /// <summary>Gets or sets the native LayerStride value.</summary>
    internal uint LayerStride
    {
        readonly get => _layerStride;
        set => _layerStride = value;
    }
}
