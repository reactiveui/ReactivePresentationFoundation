// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonContextualTabGroupsPanel.cs.
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// Lays out the headers of the contextual tab groups side by side, each as wide as the headers of its tabs, which the panel of the tab headers measured.
/// A group that does not fit is clipped, and a group with a cut off header shows its label as a tooltip. The panel draws the separators between the groups.
/// </summary>
public class RibbonContextualTabGroupsPanel : Panel
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonContextualTabGroupsPanel));

    /// <summary>The difference between the width of the tabs and the remaining space below which they are the same, which keeps the text of a header from being trimmed.</summary>
    private const double DesiredWidthEpsilon = 1e-10;

    /// <summary>The thickness of the pen that draws the separators.</summary>
    private const double SeparatorThickness = 1.0;

    /// <summary>The height of the border of the groups that is not part of their arrangement.</summary>
    private const double ArrangeHeightDelta = 1.0;

    /// <summary>The pen that draws the separators between the groups.</summary>
    private Pen _separatorPen;

    /// <summary>Gets the ribbon the groups belong to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets a value indicating whether the panel of the tab headers waits for this panel to be measured.</summary>
    internal bool WaitingForMeasure { get; set; }

    /// <summary>Gets the items control the panel hosts the headers of.</summary>
    private RibbonContextualTabGroupItemsControl ParentItemsControl => ItemsControl.GetItemsOwner(this) as RibbonContextualTabGroupItemsControl;

    /// <summary>Gets the pen that draws the separators between the groups; null while the ribbon has no border brush.</summary>
    private Pen SeparatorPen
    {
        get
        {
            if (_separatorPen is null && Ribbon is { BorderBrush: { } borderBrush })
            {
                _separatorPen = new(borderBrush.Clone(), SeparatorThickness);
            }

            return _separatorPen;
        }
    }

    /// <summary>Forgets the pen of the separators, as the border brush of the ribbon changed.</summary>
    internal void OnNotifyRibbonBorderBrushChanged()
    {
        _separatorPen = null;
        InvalidateVisual();
    }

    /// <summary>Measures the groups: each as wide as the headers of its tabs, or what is left of the space.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the groups take.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size desiredSize = default;

        // Do not measure the groups while the tabs are not ready yet or the ribbon is collapsed.
        if (Ribbon is not { IsCollapsed: false } ribbon)
        {
            return desiredSize;
        }

        var remainingSpace = availableSize.Width;
        var invalidateTabHeadersPanel = false;
        var tabHeadersPanel = ribbon.RibbonTabHeaderItemsControl?.InternalItemsHost as RibbonTabHeadersPanel;
        var tabHeadersPanelSpaceAvailable = tabHeadersPanel?.SpaceAvailable ?? 0.0;
        foreach (UIElement child in InternalChildren)
        {
            if (child is not RibbonContextualTabGroup tabGroupHeader)
            {
                continue;
            }

            var width = MeasureGroup(tabGroupHeader, availableSize, remainingSpace, tabHeadersPanelSpaceAvailable, ref invalidateTabHeadersPanel);
            remainingSpace -= width;
            desiredSize.Width += width;
            desiredSize.Height = Math.Max(desiredSize.Height, tabGroupHeader.DesiredSize.Height);
        }

        if (WaitingForMeasure || invalidateTabHeadersPanel)
        {
            tabHeadersPanel?.InvalidateMeasure();
        }

        return desiredSize;
    }

    /// <summary>Arranges the groups one after the other at the bottom of the panel.</summary>
    /// <param name="finalSize">The space the panel has.</param>
    /// <returns>The size the panel takes.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var startX = 0.0;
        foreach (UIElement child in InternalChildren)
        {
            if (child is not RibbonContextualTabGroup tabGroupHeader)
            {
                continue;
            }

            var width = Math.Max(tabGroupHeader.ArrangeWidth, 0);
            var height = tabGroupHeader.DesiredSize.Height;
            tabGroupHeader.ArrangeX = startX;
            tabGroupHeader.Arrange(new(startX, finalSize.Height - height, width, Math.Max(0.0, height - ArrangeHeightDelta)));
            startX += width;
        }

        // The separators are drawn when the panel renders.
        InvalidateVisual();
        return finalSize;
    }

    /// <summary>Draws the separators between the groups, unless the desktop uses high contrast.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!SystemParameters.HighContrast && SeparatorPen is { } separatorPen)
        {
            DrawSeparators(drawingContext, separatorPen);
        }

        base.OnRender(drawingContext);
    }

    /// <summary>Records in the items control that this panel hosts its groups.</summary>
    /// <param name="oldIsItemsHost">Whether the panel was the host.</param>
    /// <param name="newIsItemsHost">Whether the panel is the host.</param>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        var groupHeaderItemsControl = ParentItemsControl;
        if (groupHeaderItemsControl is null)
        {
            return;
        }

        if (newIsItemsHost)
        {
            groupHeaderItemsControl.InternalItemsHost = this;
        }
        else if (ReferenceEquals(groupHeaderItemsControl.InternalItemsHost, this))
        {
            groupHeaderItemsControl.InternalItemsHost = null;
        }
    }

    /// <summary>
    /// Measures a group: first as wide as its header needs, to know whether the headers of its tabs are to be padded, then as wide as its tabs, or as the
    /// space that is left.
    /// </summary>
    /// <param name="tabGroupHeader">The group.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="remainingSpace">The width that is left for the group.</param>
    /// <param name="tabHeadersPanelSpaceAvailable">The width the panel of the tab headers does not use.</param>
    /// <param name="invalidateTabHeadersPanel">Set to true when the panel of the tab headers is to pad its headers.</param>
    /// <returns>The width the group takes; zero for a group that is not shown.</returns>
    private static double MeasureGroup(RibbonContextualTabGroup tabGroupHeader, Size availableSize, double remainingSpace, double tabHeadersPanelSpaceAvailable, ref bool invalidateTabHeadersPanel)
    {
        tabGroupHeader.ArrangeWidth = 0;
        tabGroupHeader.ArrangeX = 0;
        tabGroupHeader.IdealDesiredWidth = 0.0;
        if (tabGroupHeader.Visibility != Visibility.Visible || tabGroupHeader.FirstVisibleTab is null || !DoubleUtil.GreaterThanOrClose(remainingSpace, 0.0))
        {
            return 0.0;
        }

        // Measure the widest the header gets: the headers of the tabs are to be padded when it is wider than they are, and the label needs a tooltip when it is cut off.
        tabGroupHeader.Measure(new(double.PositiveInfinity, availableSize.Height));
        tabGroupHeader.IdealDesiredWidth = tabGroupHeader.DesiredSize.Width;

        // The panel of the tab headers is measured again when it has space to pad its headers.
        var desiredExtraPadding = tabGroupHeader.IdealDesiredWidth - tabGroupHeader.TabsDesiredWidth;
        if (DoubleUtil.GreaterThan(desiredExtraPadding, 0.0) && DoubleUtil.GreaterThan(tabHeadersPanelSpaceAvailable, 0.0))
        {
            invalidateTabHeadersPanel = true;
        }

        // A text is very sensitive to a minute difference of the space and shows an ellipsis without need, so a difference this small is none.
        var width = tabGroupHeader.TabsDesiredWidth;
        if (Math.Abs(tabGroupHeader.TabsDesiredWidth - remainingSpace) > DesiredWidthEpsilon)
        {
            // Clip on the left side.
            width = Math.Min(tabGroupHeader.TabsDesiredWidth, remainingSpace);
        }

        tabGroupHeader.ArrangeWidth = width;
        tabGroupHeader.Measure(new(width, availableSize.Height));
        tabGroupHeader.ShowLabelToolTip = DoubleUtil.GreaterThan(tabGroupHeader.IdealDesiredWidth, width);
        return width;
    }

    /// <summary>Draws a line to the right of each group that is shown, and to the left of the first.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="separatorPen">The pen.</param>
    private void DrawSeparators(DrawingContext drawingContext, Pen separatorPen)
    {
        var separatorHeight = 0.0;
        if (Ribbon?.RibbonTabHeaderItemsControl?.InternalItemsHost is { } tabHeadersHost)
        {
            separatorHeight = tabHeadersHost.ActualHeight - RibbonContextualTabGroup.TabHeaderSeparatorHeightDelta;
        }

        foreach (UIElement child in InternalChildren)
        {
            if (child is not RibbonContextualTabGroup { Visibility: Visibility.Visible, ArrangeWidth: > 0 } tabGroupHeader)
            {
                continue;
            }

            var startX = tabGroupHeader.ArrangeX;
            if (DoubleUtil.AreClose(startX, 0.0))
            {
                // The first group has a line on its left as well.
                drawingContext.DrawLine(separatorPen, new(startX, ActualHeight), new(startX, ActualHeight + separatorHeight));
            }

            // The line on the right is where the headers of the tabs of the group end.
            var endX = startX + tabGroupHeader.TabsDesiredWidth;
            drawingContext.DrawLine(separatorPen, new(endX, ActualHeight), new(endX, ActualHeight + separatorHeight));
        }
    }
}
