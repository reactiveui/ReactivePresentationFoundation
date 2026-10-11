// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Quad.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Holds the four corners of the quadrangle that connects the tips of two neighbouring stroke nodes.</summary>
internal readonly record struct Quad
{
    /// <summary>The index of the third corner.</summary>
    private const int ThirdCorner = 2;

    /// <summary>The index of the fourth corner.</summary>
    private const int FourthCorner = 3;

    /// <summary>Initializes a new instance of the <see cref="Quad"/> struct.</summary>
    /// <param name="a">The first corner, where the first side begins on the begin node.</param>
    /// <param name="b">The second corner, where the first side ends on the end node.</param>
    /// <param name="c">The third corner, on the end node.</param>
    /// <param name="d">The fourth corner, on the begin node.</param>
    internal Quad(Point a, Point b, Point c, Point d)
    {
        A = a;
        B = b;
        C = c;
        D = d;
    }

    /// <summary>Gets the quad that has no area.</summary>
    internal static Quad Empty => default;

    /// <summary>Gets the first corner, where the first side begins on the begin node.</summary>
    internal Point A { get; }

    /// <summary>Gets the second corner, where the first side ends on the end node.</summary>
    internal Point B { get; }

    /// <summary>Gets the third corner, on the end node.</summary>
    internal Point C { get; }

    /// <summary>Gets the fourth corner, on the begin node.</summary>
    internal Point D { get; }

    /// <summary>Gets a value indicating whether the quad has no area, which is when its first two and its last two corners coincide.</summary>
    internal bool IsEmpty => A == B && C == D;

    /// <summary>Gets the smallest rectangle that contains the quad, or an empty rectangle when the quad is empty.</summary>
    internal Rect Bounds
    {
        get
        {
            if (IsEmpty)
            {
                return Rect.Empty;
            }

            Rect first = new(A, B);
            Rect second = new(C, D);
            return Rect.Union(first, second);
        }
    }

    /// <summary>Gets a corner of the quad.</summary>
    /// <param name="index">The index of the corner from zero to three.</param>
    internal Point this[int index] => index switch
    {
        0 => A,
        1 => B,
        ThirdCorner => C,
        FourthCorner => D,
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };
}

#nullable restore annotations
