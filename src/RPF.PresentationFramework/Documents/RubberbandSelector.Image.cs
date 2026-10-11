// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/RubberbandSelector.cs.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <content>The image of the rectangle.</content>
internal sealed partial class RubberbandSelector
{
    /// <summary>The number of device independent pixels per inch of the screen, which the image of the area is rendered at.</summary>
    private const double ScreenDpi = 96;

    /// <summary>Renders an area of a page into an image.</summary>
    /// <param name="page">The page.</param>
    /// <param name="rect">The area in the coordinates of the page.</param>
    /// <returns>The image, which is as large as the area in pixels.</returns>
    private static RenderTargetBitmap RenderArea(FixedPage page, Rect rect)
    {
        var data = new RenderTargetBitmap((int)rect.Width, (int)rect.Height, ScreenDpi, ScreenDpi, PixelFormats.Pbgra32);
        data.Render(GetVisual(page, -rect.Left, -rect.Top));
        return data;
    }

    /// <summary>Copies what a page draws into a visual tree that is moved by an offset.</summary>
    /// <param name="page">The page.</param>
    /// <param name="offsetX">The horizontal offset.</param>
    /// <param name="offsetY">The vertical offset.</param>
    /// <returns>The root of the copy.</returns>
    private static ContainerVisual GetVisual(FixedPage page, double offsetX, double offsetY)
    {
        var root = new ContainerVisual();
        var visual = new DrawingVisual { Offset = new(offsetX, offsetY) };
        _ = root.Children.Add(visual);
        using (var context = visual.RenderOpen())
        {
            if (VisualTreeHelper.GetDrawing(page) is { } drawing)
            {
                context.DrawDrawing(drawing);
            }
        }

        CloneChildren(visual, page);
        return root;
    }

    /// <summary>Copies a visual and its descendants below a parent.</summary>
    /// <param name="parent">The parent of the copy.</param>
    /// <param name="old">The visual to copy.</param>
    private static void CloneVisualTree(ContainerVisual parent, Visual old)
    {
        DrawingVisual visual = new()
        {
            Clip = VisualTreeHelper.GetClip(old),
            Offset = VisualTreeHelper.GetOffset(old),
            Transform = VisualTreeHelper.GetTransform(old),
            Opacity = VisualTreeHelper.GetOpacity(old),
            OpacityMask = VisualTreeHelper.GetOpacityMask(old),
        };
        _ = parent.Children.Add(visual);
        using (var context = visual.RenderOpen())
        {
            if (VisualTreeHelper.GetDrawing(old) is { } drawing)
            {
                context.DrawDrawing(drawing);
            }
        }

        CloneChildren(visual, old);
    }

    /// <summary>Copies the child visuals of a visual below the copy of the visual.</summary>
    /// <param name="parent">The copy.</param>
    /// <param name="old">The visual whose children to copy.</param>
    private static void CloneChildren(ContainerVisual parent, Visual old)
    {
        var count = VisualTreeHelper.GetChildrenCount(old);
        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(old, index) is Visual child)
            {
                CloneVisualTree(parent, child);
            }
        }
    }
}
