// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Creates real immutable brushes for shared framework paint defaults.</summary>
public static class FrozenBrushes
{
    /// <summary>Creates an independent solid-color brush and releases its creator dispatcher through freezing.</summary>
    /// <param name="color">The immutable source color.</param>
    /// <returns>A frozen solid-color brush readable from any dispatcher.</returns>
    public static System.Windows.Media.SolidColorBrush Create(System.Windows.Media.Color color)
    {
        var brush = new System.Windows.Media.SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
