// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Creates drawings that the renderer rejects with a <see cref="NotSupportedException"/> when painting.</summary>
internal static class UnsupportedDrawing
{
    /// <summary>The edge of the rejected rectangle.</summary>
    private const double Edge = 4;

    /// <summary>Creates a drawing filled with a brush kind the renderer cannot paint.</summary>
    /// <returns>The drawing.</returns>
    internal static DrawingGroup Create()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Effect.ImplicitInput, null, new RectangleGeometry(new(0, 0, Edge, Edge))));
        return group;
    }
}
