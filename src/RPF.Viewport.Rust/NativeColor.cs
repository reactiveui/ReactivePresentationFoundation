// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Color record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeColor
{
    /// <summary>Stores the native Red field.</summary>
    private float _red;

    /// <summary>Stores the native Green field.</summary>
    private float _green;

    /// <summary>Stores the native Blue field.</summary>
    private float _blue;

    /// <summary>Stores the native Alpha field.</summary>
    private float _alpha;

    /// <summary>Gets or sets the native Red value.</summary>
    internal float Red
    {
        readonly get => _red;
        set => _red = value;
    }

    /// <summary>Gets or sets the native Green value.</summary>
    internal float Green
    {
        readonly get => _green;
        set => _green = value;
    }

    /// <summary>Gets or sets the native Blue value.</summary>
    internal float Blue
    {
        readonly get => _blue;
        set => _blue = value;
    }

    /// <summary>Gets or sets the native Alpha value.</summary>
    internal float Alpha
    {
        readonly get => _alpha;
        set => _alpha = value;
    }
}
