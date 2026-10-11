// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides visual hit tester behavior.</summary>
public static class VisualHitTester
{
    /// <summary>Performs the hit test operation.</summary>
    /// <param name = "root">The root value.</param>
    /// <param name = "point">The point value.</param>
    /// <returns>The operation result.</returns>
    public static Visual? HitTest(Visual root, Point point)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is UIElement { Visibility: not Visibility.Visible })
        {
            return null;
        }

        var local = new Point(point.X - root.Bounds.X, point.Y - root.Bounds.Y);
        if (local.X < 0 || local.Y < 0 || local.X >= root.Bounds.Width || local.Y >= root.Bounds.Height)
        {
            return null;
        }

        for (var index = root.VisualChildren.Count - 1; index >= 0; index--)
        {
            var child = HitTest(root.VisualChildren[index], local);
            if (child is not null)
            {
                return child;
            }
        }

        return root;
    }
}
