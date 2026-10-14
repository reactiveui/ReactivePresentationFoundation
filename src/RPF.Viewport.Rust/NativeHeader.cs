// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Header record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeHeader
{
    /// <summary>Stores the native Version field.</summary>
    private uint _version;

    /// <summary>Stores the native Size field.</summary>
    private uint _size;

    /// <summary>Gets or sets the native Version value.</summary>
    internal uint Version
    {
        readonly get => _version;
        set => _version = value;
    }

    /// <summary>Gets or sets the native Size value.</summary>
    internal uint Size
    {
        readonly get => _size;
        set => _size = value;
    }
}
