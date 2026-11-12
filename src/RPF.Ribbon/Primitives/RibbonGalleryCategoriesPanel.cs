// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon gallery categories panel.</summary>
public class RibbonGalleryCategoriesPanel : Panel, IProvideStarLayoutInfoBase, IScrollInfo
{
    /// <summary>Gets or sets a value indicating whether can horizontally scroll applies.</summary>
    public bool CanHorizontallyScroll { get; set; }

    /// <summary>Gets or sets a value indicating whether can vertically scroll applies.</summary>
    public bool CanVerticallyScroll { get; set; }

    /// <summary>Gets the extent height.</summary>
    public double ExtentHeight { get; }

    /// <summary>Gets the extent width.</summary>
    public double ExtentWidth { get; }

    /// <summary>Gets the horizontal offset.</summary>
    public double HorizontalOffset { get; }

    /// <summary>Gets or sets the scroll owner.</summary>
    public ScrollViewer ScrollOwner { get; set; }

    /// <summary>Gets the target element.</summary>
    public UIElement TargetElement { get; } = new();

    /// <summary>Gets the vertical offset.</summary>
    public double VerticalOffset { get; }

    /// <summary>Gets the viewport height.</summary>
    public double ViewportHeight { get; }

    /// <summary>Gets the viewport width.</summary>
    public double ViewportWidth { get; }

    /// <summary>Performs the line down operation.</summary>
    public void LineDown() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.LineDown is not implemented by RPF yet.");

    /// <summary>Performs the line left operation.</summary>
    public void LineLeft() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.LineLeft is not implemented by RPF yet.");

    /// <summary>Performs the line right operation.</summary>
    public void LineRight() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.LineRight is not implemented by RPF yet.");

    /// <summary>Performs the line up operation.</summary>
    public void LineUp() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.LineUp is not implemented by RPF yet.");

    /// <summary>Performs the make visible operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns>The rect.</returns>
    public Rect MakeVisible(Visual visual, Rect rectangle) => throw new NotSupportedException("RibbonGalleryCategoriesPanel.MakeVisible is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel down operation.</summary>
    public void MouseWheelDown() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.MouseWheelDown is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel left operation.</summary>
    public void MouseWheelLeft() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.MouseWheelLeft is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel right operation.</summary>
    public void MouseWheelRight() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.MouseWheelRight is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel up operation.</summary>
    public void MouseWheelUp() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.MouseWheelUp is not implemented by RPF yet.");

    /// <summary>Responds to the initialize layout notification.</summary>
    public void OnInitializeLayout() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.OnInitializeLayout is not implemented by RPF yet.");

    /// <summary>Performs the page down operation.</summary>
    public void PageDown() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.PageDown is not implemented by RPF yet.");

    /// <summary>Performs the page left operation.</summary>
    public void PageLeft() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.PageLeft is not implemented by RPF yet.");

    /// <summary>Performs the page right operation.</summary>
    public void PageRight() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.PageRight is not implemented by RPF yet.");

    /// <summary>Performs the page up operation.</summary>
    public void PageUp() => throw new NotSupportedException("RibbonGalleryCategoriesPanel.PageUp is not implemented by RPF yet.");

    /// <summary>Sets the horizontal offset.</summary>
    /// <param name="offset">The offset.</param>
    public void SetHorizontalOffset(double offset) => throw new NotSupportedException("RibbonGalleryCategoriesPanel.SetHorizontalOffset is not implemented by RPF yet.");

    /// <summary>Sets the vertical offset.</summary>
    /// <param name="offset">The offset.</param>
    public void SetVerticalOffset(double offset) => throw new NotSupportedException("RibbonGalleryCategoriesPanel.SetVerticalOffset is not implemented by RPF yet.");
}
