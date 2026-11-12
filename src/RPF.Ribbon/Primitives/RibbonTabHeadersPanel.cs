// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon tab headers panel.</summary>
public class RibbonTabHeadersPanel : Panel, IScrollInfo
{
    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonTabHeadersPanel), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonTabHeadersPanel"/> class.</summary>
    static RibbonTabHeadersPanel()
    {
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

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

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the scroll owner.</summary>
    public ScrollViewer ScrollOwner { get; set; }

    /// <summary>Gets the vertical offset.</summary>
    public double VerticalOffset { get; }

    /// <summary>Gets the viewport height.</summary>
    public double ViewportHeight { get; }

    /// <summary>Gets the viewport width.</summary>
    public double ViewportWidth { get; }

    /// <summary>Performs the line down operation.</summary>
    public void LineDown() => throw new NotSupportedException("RibbonTabHeadersPanel.LineDown is not implemented by RPF yet.");

    /// <summary>Performs the line left operation.</summary>
    public void LineLeft() => throw new NotSupportedException("RibbonTabHeadersPanel.LineLeft is not implemented by RPF yet.");

    /// <summary>Performs the line right operation.</summary>
    public void LineRight() => throw new NotSupportedException("RibbonTabHeadersPanel.LineRight is not implemented by RPF yet.");

    /// <summary>Performs the line up operation.</summary>
    public void LineUp() => throw new NotSupportedException("RibbonTabHeadersPanel.LineUp is not implemented by RPF yet.");

    /// <summary>Performs the make visible operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns>The rect.</returns>
    public Rect MakeVisible(Visual visual, Rect rectangle) => throw new NotSupportedException("RibbonTabHeadersPanel.MakeVisible is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel down operation.</summary>
    public void MouseWheelDown() => throw new NotSupportedException("RibbonTabHeadersPanel.MouseWheelDown is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel left operation.</summary>
    public void MouseWheelLeft() => throw new NotSupportedException("RibbonTabHeadersPanel.MouseWheelLeft is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel right operation.</summary>
    public void MouseWheelRight() => throw new NotSupportedException("RibbonTabHeadersPanel.MouseWheelRight is not implemented by RPF yet.");

    /// <summary>Performs the mouse wheel up operation.</summary>
    public void MouseWheelUp() => throw new NotSupportedException("RibbonTabHeadersPanel.MouseWheelUp is not implemented by RPF yet.");

    /// <summary>Performs the page down operation.</summary>
    public void PageDown() => throw new NotSupportedException("RibbonTabHeadersPanel.PageDown is not implemented by RPF yet.");

    /// <summary>Performs the page left operation.</summary>
    public void PageLeft() => throw new NotSupportedException("RibbonTabHeadersPanel.PageLeft is not implemented by RPF yet.");

    /// <summary>Performs the page right operation.</summary>
    public void PageRight() => throw new NotSupportedException("RibbonTabHeadersPanel.PageRight is not implemented by RPF yet.");

    /// <summary>Performs the page up operation.</summary>
    public void PageUp() => throw new NotSupportedException("RibbonTabHeadersPanel.PageUp is not implemented by RPF yet.");

    /// <summary>Sets the horizontal offset.</summary>
    /// <param name="offset">The offset.</param>
    public void SetHorizontalOffset(double offset) => throw new NotSupportedException("RibbonTabHeadersPanel.SetHorizontalOffset is not implemented by RPF yet.");

    /// <summary>Sets the vertical offset.</summary>
    /// <param name="offset">The offset.</param>
    public void SetVerticalOffset(double offset) => throw new NotSupportedException("RibbonTabHeadersPanel.SetVerticalOffset is not implemented by RPF yet.");
}
