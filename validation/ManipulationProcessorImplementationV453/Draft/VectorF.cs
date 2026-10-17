// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation; see ../LICENSE.TXT.

#nullable disable

using System;

namespace System.Windows.Input.Manipulations;

/// <summary>Single-precision vector arithmetic consumed by real processing.</summary>
internal struct VectorF
{
    private float x;
    private float y;

    internal VectorF(float x, float y)
    {
        this.x = x;
        this.y = y;
    }

    internal float X
    {
        get { return x; }
        set { x = value; }
    }

    internal float Y
    {
        get { return y; }
        set { y = value; }
    }

    public static explicit operator PointF(VectorF vector)
    {
        return new PointF(vector.x, vector.y);
    }

    public static VectorF operator +(VectorF vector1, VectorF vector2)
    {
        return new VectorF(vector1.x + vector2.x, vector1.y + vector2.y);
    }

    public static float operator *(VectorF vector1, VectorF vector2)
    {
        return (vector1.x * vector2.x) + (vector1.y * vector2.y);
    }

    internal float Length
    {
        get { return (float)Math.Sqrt(LengthSquared); }
    }

    internal float LengthSquared
    {
        get { return this * this; }
    }

    internal void Normalize()
    {
        float length = Length;
        x /= length;
        y /= length;
    }

    internal static float AngleBetween(VectorF vector1, VectorF vector2)
    {
        vector1.Normalize();
        vector2.Normalize();
        double angle = Math.Atan2(vector2.y, vector2.x) - Math.Atan2(vector1.y, vector1.x);
        if (angle > Math.PI)
        {
            angle -= Math.PI * 2.0;
        }
        else if (angle < -Math.PI)
        {
            angle += Math.PI * 2.0;
        }

        return (float)angle;
    }
}
