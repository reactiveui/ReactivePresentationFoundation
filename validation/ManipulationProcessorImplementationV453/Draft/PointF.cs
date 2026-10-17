// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation; see ../LICENSE.TXT.

#nullable disable

namespace System.Windows.Input.Manipulations;

/// <summary>Single-precision geometry consumed by the manipulation sequence.</summary>
internal readonly struct PointF
{
    private readonly float x;
    private readonly float y;

    internal PointF(float x, float y)
    {
        this.x = x;
        this.y = y;
    }

    internal float X => x;

    internal float Y => y;

    public static VectorF operator -(in PointF point1, in PointF point2)
    {
        return new VectorF(point1.x - point2.x, point1.y - point2.y);
    }
}
