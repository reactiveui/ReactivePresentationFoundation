// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation; see ../LICENSE.TXT.

#nullable disable

using System;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Single-precision vector arithmetic consumed by real processing.</summary>
internal struct VectorF : IEquatable<VectorF>
{
    /// <summary>The number of radians in a full turn, expressed as a multiple of pi.</summary>
    private const double FullTurnMultiplier = 2.0;

    /// <summary>Stores the x.</summary>
    private float _x;

    /// <summary>Stores the y.</summary>
    private float _y;

    /// <summary>Initializes a new instance of the <see cref="VectorF"/> struct.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    internal VectorF(float x, float y)
    {
        _x = x;
        _y = y;
    }

    /// <summary>Gets or sets the horizontal component.</summary>
    internal float X
    {
        readonly get => _x;
        set => _x = value;
    }

    /// <summary>Gets or sets the vertical component.</summary>
    internal float Y
    {
        readonly get => _y;
        set => _y = value;
    }

    /// <summary>Gets the vector magnitude.</summary>
    internal readonly float Length => (float)Math.Sqrt(LengthSquared);

    /// <summary>Gets the squared vector magnitude.</summary>
    internal readonly float LengthSquared => this * this;

    public static explicit operator PointF(VectorF vector)
    {
        return new(vector._x, vector._y);
    }

    public static VectorF operator +(VectorF vector1, VectorF vector2)
    {
        return new(vector1._x + vector2._x, vector1._y + vector2._y);
    }

    public static float operator *(VectorF vector1, VectorF vector2)
    {
        return (vector1._x * vector2._x) + (vector1._y * vector2._y);
    }

    /// <inheritdoc />
    public readonly bool Equals(VectorF other) => _x.CompareTo(other._x) == 0 && _y.CompareTo(other._y) == 0;

    /// <inheritdoc />
    public override readonly bool Equals(object obj) => obj is VectorF other && Equals(other);

    /// <inheritdoc />
    [SuppressMessage("Compatibility", "SST1482", Justification =
        "VectorF is a value type: hash collections store a key copy, so mutating the original cannot change the stored key. Component hashing preserves value equality.")]
    public override readonly int GetHashCode() => HashCode.Combine(X, Y);

    /// <summary>Computes the signed angle between normalized copies of the vectors.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>The signed angle in radians.</returns>
    internal static float AngleBetween(VectorF vector1, VectorF vector2)
    {
        vector1.Normalize();
        vector2.Normalize();
        double angle = Math.Atan2(vector2._y, vector2._x) - Math.Atan2(vector1._y, vector1._x);
        if (angle > Math.PI)
        {
            angle -= Math.PI * FullTurnMultiplier;
        }
        else if (angle < -Math.PI)
        {
            angle += Math.PI * FullTurnMultiplier;
        }

        return (float)angle;
    }

    /// <summary>Scales the components by their magnitude.</summary>
    internal void Normalize()
    {
        float length = Length;
        _x /= length;
        _y /= length;
    }
}
