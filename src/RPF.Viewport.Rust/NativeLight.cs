// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Light record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeLight
{
    /// <summary>Stores the native Kind field.</summary>
    private uint _kind;

    /// <summary>Stores the native Reserved field.</summary>
    private uint _reserved;

    /// <summary>Stores the native Color field.</summary>
    private NativeVector _color;

    /// <summary>Stores the native Range field.</summary>
    private float _range;

    /// <summary>Stores the native Position field.</summary>
    private NativeVector _position;

    /// <summary>Stores the native ConstantAttenuation field.</summary>
    private float _constantAttenuation;

    /// <summary>Stores the native Direction field.</summary>
    private NativeVector _direction;

    /// <summary>Stores the native LinearAttenuation field.</summary>
    private float _linearAttenuation;

    /// <summary>Stores the native QuadraticAttenuation field.</summary>
    private float _quadraticAttenuation;

    /// <summary>Stores the native InnerCone field.</summary>
    private float _innerCone;

    /// <summary>Stores the native OuterCone field.</summary>
    private float _outerCone;

    /// <summary>Stores the native ReservedTail field.</summary>
    private uint _reservedTail;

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

    /// <summary>Gets or sets the native Color value.</summary>
    internal NativeVector Color
    {
        readonly get => _color;
        set => _color = value;
    }

    /// <summary>Gets or sets the native Range value.</summary>
    internal float Range
    {
        readonly get => _range;
        set => _range = value;
    }

    /// <summary>Gets or sets the native Position value.</summary>
    internal NativeVector Position
    {
        readonly get => _position;
        set => _position = value;
    }

    /// <summary>Gets or sets the native ConstantAttenuation value.</summary>
    internal float ConstantAttenuation
    {
        readonly get => _constantAttenuation;
        set => _constantAttenuation = value;
    }

    /// <summary>Gets or sets the native Direction value.</summary>
    internal NativeVector Direction
    {
        readonly get => _direction;
        set => _direction = value;
    }

    /// <summary>Gets or sets the native LinearAttenuation value.</summary>
    internal float LinearAttenuation
    {
        readonly get => _linearAttenuation;
        set => _linearAttenuation = value;
    }

    /// <summary>Gets or sets the native QuadraticAttenuation value.</summary>
    internal float QuadraticAttenuation
    {
        readonly get => _quadraticAttenuation;
        set => _quadraticAttenuation = value;
    }

    /// <summary>Gets or sets the native InnerCone value.</summary>
    internal float InnerCone
    {
        readonly get => _innerCone;
        set => _innerCone = value;
    }

    /// <summary>Gets or sets the native OuterCone value.</summary>
    internal float OuterCone
    {
        readonly get => _outerCone;
        set => _outerCone = value;
    }

    /// <summary>Gets or sets the native ReservedTail value.</summary>
    internal uint ReservedTail
    {
        readonly get => _reservedTail;
        set => _reservedTail = value;
    }
}
