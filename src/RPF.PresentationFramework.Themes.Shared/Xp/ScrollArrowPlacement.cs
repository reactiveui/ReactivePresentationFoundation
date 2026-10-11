// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>Draws the arrow of a scroll bar button and keeps the transform that places it until the chrome is laid out again.</summary>
internal sealed class ScrollArrowPlacement
{
    /// <summary>Stores the transform that places the arrow.</summary>
    private MatrixTransform? _transform;

    /// <summary>Stores the arrow the transform was created for.</summary>
    private ScrollGlyph _glyph;

    /// <summary>Forgets the transform, because the size of the chrome may have changed.</summary>
    internal void Reset() => _transform = null;

    /// <summary>Draws an arrow in the middle of the bounds, smaller when the bounds are.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyph">The arrow.</param>
    /// <param name="brush">The brush of the arrow.</param>
    internal void Draw(DrawingContext dc, Rect bounds, ScrollGlyph glyph, Brush brush)
    {
        if (_transform is null || _glyph != glyph)
        {
            _transform = ScrollChromeParts.CreateArrowTransform(bounds, glyph);
            _glyph = glyph;
        }

        if (_transform is null)
        {
            return;
        }

        dc.PushTransform(_transform);
        dc.DrawGeometry(brush, null, ScrollChromeParts.SelectArrow(glyph));
        dc.Pop();
    }
}
