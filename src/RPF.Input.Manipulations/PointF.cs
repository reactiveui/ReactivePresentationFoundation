// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation; see ../LICENSE.TXT.

#nullable disable

namespace System.Windows.Input.Manipulations;

/// <summary>Single-precision geometry consumed by the manipulation sequence.</summary>
internal readonly struct PointF : IEquatable<PointF>
{
    /// <summary>Stores the x.</summary>
    private readonly float _x;

    /// <summary>Stores the y.</summary>
    private readonly float _y;

    /// <summary>Initializes a new instance of the <see cref="PointF"/> struct.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    internal PointF(float x, float y)
    {
        _x = x;
        _y = y;
    }

    /// <summary>Gets the horizontal coordinate.</summary>
    internal float X => _x;

    /// <summary>Gets the vertical coordinate.</summary>
    internal float Y => _y;

    public static VectorF operator -(in PointF point1, in PointF point2)
    {
        return new(point1._x - point2._x, point1._y - point2._y);
    }

    /// <inheritdoc />
    public bool Equals(PointF other) => _x.CompareTo(other._x) == 0 && _y.CompareTo(other._y) == 0;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is PointF other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(_x, _y);
}
