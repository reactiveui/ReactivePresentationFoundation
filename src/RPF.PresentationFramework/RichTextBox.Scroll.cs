// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Resolves the geometry of the viewport of the document.</summary>
public partial class RichTextBox
{
    /// <summary>The bounded number of layout passes while the document changes during layout.</summary>
    private const int ScrollResolutionPasses = 4;

    /// <summary>The resolved document viewport, in the coordinates of the view.</summary>
    private Rect _richViewport;

    /// <summary>Checks whether a point is within a rectangle.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point is contained.</returns>
    private static bool ContainsScrollPoint(Rect rectangle, Point point) =>
        point.X >= rectangle.X && point.X < rectangle.Right && point.Y >= rectangle.Y && point.Y < rectangle.Bottom;

    /// <summary>Shapes the document at the width of the view and publishes the viewport.</summary>
    /// <param name="size">The size of the view.</param>
    /// <returns>The resolved document layout.</returns>
    private RichLayout ResolveScrollLayout(Size size) => ResolveScrollLayout(size, true);

    /// <summary>Shapes the document at the width of the view.</summary>
    /// <param name="size">The size of the view.</param>
    /// <param name="publishViewport">Whether to publish the viewport and clamp the offsets.</param>
    /// <returns>The resolved document layout.</returns>
    private RichLayout ResolveScrollLayout(Size size, bool publishViewport)
    {
        var width = double.IsFinite(size.Width) ? Math.Max(1, size.Width) : double.PositiveInfinity;
        var layout = _layoutSource is { } source ? source.BuildLayout(width) : BuildLayout(width);
        if (publishViewport)
        {
            _richViewport = new(0, 0, size.Width, size.Height);
            ClampVerticalOffset(layout);
        }

        return layout;
    }
}
