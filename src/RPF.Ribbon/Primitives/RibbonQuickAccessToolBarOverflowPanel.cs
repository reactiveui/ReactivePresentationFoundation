// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonQuickAccessToolBarOverflowPanel.cs.

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Shows the controls of the quick access toolbar that do not fit into the toolbar, side by side, in the popup of the overflow button.</summary>
public class RibbonQuickAccessToolBarOverflowPanel : Panel
{
    /// <summary>Measures the controls without a limit of width and sums up their widths.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var panelDesiredSize = default(Size);
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            child.Measure(new(double.PositiveInfinity, availableSize.Height));
            panelDesiredSize.Width += child.DesiredSize.Width;
            panelDesiredSize.Height = Math.Max(panelDesiredSize.Height, child.DesiredSize.Height);
        }

        return panelDesiredSize;
    }

    /// <summary>Arranges the controls side by side, each with its desired width and at least the height of the panel.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = Children;
        var childRect = new Rect(finalSize);
        var previousChildSize = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            childRect.X += previousChildSize;
            previousChildSize = child.DesiredSize.Width;
            childRect.Width = previousChildSize;
            childRect.Height = Math.Max(finalSize.Height, child.DesiredSize.Height);
            child.Arrange(childRect);
        }

        return finalSize;
    }
}
