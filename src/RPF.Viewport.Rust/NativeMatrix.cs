// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Matrix record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeMatrix
{
    /// <summary>Stores the native M11 field.</summary>
    private double _m11;

    /// <summary>Stores the native M12 field.</summary>
    private double _m12;

    /// <summary>Stores the native M13 field.</summary>
    private double _m13;

    /// <summary>Stores the native M14 field.</summary>
    private double _m14;

    /// <summary>Stores the native M21 field.</summary>
    private double _m21;

    /// <summary>Stores the native M22 field.</summary>
    private double _m22;

    /// <summary>Stores the native M23 field.</summary>
    private double _m23;

    /// <summary>Stores the native M24 field.</summary>
    private double _m24;

    /// <summary>Stores the native M31 field.</summary>
    private double _m31;

    /// <summary>Stores the native M32 field.</summary>
    private double _m32;

    /// <summary>Stores the native M33 field.</summary>
    private double _m33;

    /// <summary>Stores the native M34 field.</summary>
    private double _m34;

    /// <summary>Stores the native OffsetX field.</summary>
    private double _offsetX;

    /// <summary>Stores the native OffsetY field.</summary>
    private double _offsetY;

    /// <summary>Stores the native OffsetZ field.</summary>
    private double _offsetZ;

    /// <summary>Stores the native M44 field.</summary>
    private double _m44;

    /// <summary>Gets or sets the native M11 value.</summary>
    internal double M11
    {
        readonly get => _m11;
        set => _m11 = value;
    }

    /// <summary>Gets or sets the native M12 value.</summary>
    internal double M12
    {
        readonly get => _m12;
        set => _m12 = value;
    }

    /// <summary>Gets or sets the native M13 value.</summary>
    internal double M13
    {
        readonly get => _m13;
        set => _m13 = value;
    }

    /// <summary>Gets or sets the native M14 value.</summary>
    internal double M14
    {
        readonly get => _m14;
        set => _m14 = value;
    }

    /// <summary>Gets or sets the native M21 value.</summary>
    internal double M21
    {
        readonly get => _m21;
        set => _m21 = value;
    }

    /// <summary>Gets or sets the native M22 value.</summary>
    internal double M22
    {
        readonly get => _m22;
        set => _m22 = value;
    }

    /// <summary>Gets or sets the native M23 value.</summary>
    internal double M23
    {
        readonly get => _m23;
        set => _m23 = value;
    }

    /// <summary>Gets or sets the native M24 value.</summary>
    internal double M24
    {
        readonly get => _m24;
        set => _m24 = value;
    }

    /// <summary>Gets or sets the native M31 value.</summary>
    internal double M31
    {
        readonly get => _m31;
        set => _m31 = value;
    }

    /// <summary>Gets or sets the native M32 value.</summary>
    internal double M32
    {
        readonly get => _m32;
        set => _m32 = value;
    }

    /// <summary>Gets or sets the native M33 value.</summary>
    internal double M33
    {
        readonly get => _m33;
        set => _m33 = value;
    }

    /// <summary>Gets or sets the native M34 value.</summary>
    internal double M34
    {
        readonly get => _m34;
        set => _m34 = value;
    }

    /// <summary>Gets or sets the native OffsetX value.</summary>
    internal double OffsetX
    {
        readonly get => _offsetX;
        set => _offsetX = value;
    }

    /// <summary>Gets or sets the native OffsetY value.</summary>
    internal double OffsetY
    {
        readonly get => _offsetY;
        set => _offsetY = value;
    }

    /// <summary>Gets or sets the native OffsetZ value.</summary>
    internal double OffsetZ
    {
        readonly get => _offsetZ;
        set => _offsetZ = value;
    }

    /// <summary>Gets or sets the native M44 value.</summary>
    internal double M44
    {
        readonly get => _m44;
        set => _m44 = value;
    }
}
