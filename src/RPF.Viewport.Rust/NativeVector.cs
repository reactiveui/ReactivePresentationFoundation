// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Vector record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeVector
{
    /// <summary>Stores the native X field.</summary>
    private float _x;

    /// <summary>Stores the native Y field.</summary>
    private float _y;

    /// <summary>Stores the native Z field.</summary>
    private float _z;

    /// <summary>Gets or sets the native X value.</summary>
    internal float X
    {
        readonly get => _x;
        set => _x = value;
    }

    /// <summary>Gets or sets the native Y value.</summary>
    internal float Y
    {
        readonly get => _y;
        set => _y = value;
    }

    /// <summary>Gets or sets the native Z value.</summary>
    internal float Z
    {
        readonly get => _z;
        set => _z = value;
    }
}
