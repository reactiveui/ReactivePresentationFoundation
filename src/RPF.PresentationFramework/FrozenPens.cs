// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Creates immutable stroke resources for shared framework defaults.</summary>
internal static class FrozenPens
{
    /// <summary>Creates a pen and freezes its complete resource graph before publication.</summary>
    /// <param name="brush">The shared stroke paint.</param>
    /// <param name="thickness">The stroke thickness.</param>
    /// <returns>A pen readable from any dispatcher.</returns>
    internal static Pen Create(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }
}
