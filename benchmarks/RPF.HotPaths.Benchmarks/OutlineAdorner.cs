// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Outlines the adorned element, as a focus or validation adorner does.</summary>
/// <param name="adornedElement">The adorned element.</param>
internal sealed class OutlineAdorner(UIElement adornedElement) : Adorner(adornedElement)
{
    /// <summary>The outline pen.</summary>
    private static readonly Pen Outline = CreatePen();

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawRectangle(null, Outline, new(AdornedElement.RenderSize));

    /// <summary>Creates the frozen outline pen.</summary>
    /// <returns>The pen.</returns>
    private static Pen CreatePen()
    {
        var pen = new Pen(Brushes.Blue, 1);
        pen.Freeze();
        return pen;
    }
}
