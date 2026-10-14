// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one MaterialLayer record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeMaterialLayer
{
    /// <summary>Stores the native Kind field.</summary>
    private uint _kind;

    /// <summary>Stores the native Reserved field.</summary>
    private uint _reserved;

    /// <summary>Stores the native TextureHandle field.</summary>
    private ulong _textureHandle;

    /// <summary>Stores the native Color field.</summary>
    private NativeColor _color;

    /// <summary>Stores the native Ambient field.</summary>
    private NativeColor _ambient;

    /// <summary>Stores the native SpecularPower field.</summary>
    private float _specularPower;

    /// <summary>Stores the native Reserved0 field.</summary>
    private uint _reserved0;

    /// <summary>Stores the native Reserved1 field.</summary>
    private uint _reserved1;

    /// <summary>Stores the native Reserved2 field.</summary>
    private uint _reserved2;

    /// <summary>Gets or sets the native Kind value.</summary>
    internal uint Kind
    {
        readonly get => _kind;
        set => _kind = value;
    }

    /// <summary>Gets or sets the native Reserved value.</summary>
    internal uint Reserved
    {
        readonly get => _reserved;
        set => _reserved = value;
    }

    /// <summary>Gets or sets the native TextureHandle value.</summary>
    internal ulong TextureHandle
    {
        readonly get => _textureHandle;
        set => _textureHandle = value;
    }

    /// <summary>Gets or sets the native Color value.</summary>
    internal NativeColor Color
    {
        readonly get => _color;
        set => _color = value;
    }

    /// <summary>Gets or sets the native Ambient value.</summary>
    internal NativeColor Ambient
    {
        readonly get => _ambient;
        set => _ambient = value;
    }

    /// <summary>Gets or sets the native SpecularPower value.</summary>
    internal float SpecularPower
    {
        readonly get => _specularPower;
        set => _specularPower = value;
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

    /// <summary>Gets or sets the native Reserved2 value.</summary>
    internal uint Reserved2
    {
        readonly get => _reserved2;
        set => _reserved2 = value;
    }
}
