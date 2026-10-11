// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonTitlePanel.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// Lays out the title bar of the ribbon: the headers of the contextual tab groups above the headers of their tabs, the quick access toolbar to the left of
/// them, and the title in the space that is left, to the left of the groups when it fits there, else to their right.
/// </summary>
public class RibbonTitlePanel : Panel
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonTitlePanel));

    /// <summary>Gets the ribbon the panel belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Measures the groups, the quick access toolbar and the title, and gives each as much space as it can have.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the elements take.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size desiredSize = default;
        if (Children.Count == 0 || Ribbon is not { } ribbon)
        {
            return desiredSize;
        }

        var startContextualTabX = availableSize.Width;
        var endContextualTabX = 0.0;
        if (ribbon.ContextualTabGroupItemsControl is { Visibility: Visibility.Visible } groupHeaderItemsControl)
        {
            MeasureGroups(groupHeaderItemsControl, availableSize, ref desiredSize, out startContextualTabX, out endContextualTabX);
        }

        if (ribbon.QatTopHost is FrameworkElement qat && ribbon.TitleHost is FrameworkElement titleHost)
        {
            var availableToQat = 0.0;
            if (qat.Visibility == Visibility.Visible)
            {
                availableToQat = MeasureQuickAccessToolBar(qat, titleHost, availableSize, startContextualTabX, endContextualTabX);
                desiredSize.Width += availableToQat;
                desiredSize.Height = Math.Max(desiredSize.Height, qat.DesiredSize.Height);
            }

            MeasureTitle(titleHost, availableSize, startContextualTabX, Math.Max(endContextualTabX, availableToQat), availableToQat);
            desiredSize.Width += titleHost.DesiredSize.Width;
            desiredSize.Height = Math.Max(desiredSize.Height, titleHost.DesiredSize.Height);
        }

        // Do not take more than there is, which would clip.
        desiredSize.Width = Math.Min(desiredSize.Width, availableSize.Width);
        return desiredSize;
    }

    /// <summary>Arranges the groups above the headers of their tabs, the quick access toolbar at the left and the title next to them.</summary>
    /// <param name="finalSize">The space the panel has.</param>
    /// <returns>The size the panel takes.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Ribbon is not { } ribbon)
        {
            return finalSize;
        }

        var startContextualTabX = 0.0;
        var endContextualTabX = 0.0;
        if (ribbon.ContextualTabGroupItemsControl is { Visibility: Visibility.Visible } tabGroups)
        {
            if (tabGroups.FirstContextualTabHeader is { } firstContextualTab)
            {
                startContextualTabX = Math.Min(CalculateContextualTabGroupStartX(firstContextualTab), finalSize.Width);
            }

            endContextualTabX = Math.Min(startContextualTabX + tabGroups.DesiredSize.Width, finalSize.Width);
            tabGroups.Arrange(new(startContextualTabX, finalSize.Height - tabGroups.DesiredSize.Height, tabGroups.DesiredSize.Width, tabGroups.DesiredSize.Height));
        }

        var qatDesiredWidth = 0.0;
        if (ribbon.QatTopHost is { } qat)
        {
            qatDesiredWidth = qat.DesiredSize.Width;
            qat.Arrange(new(0, 0.0, qatDesiredWidth, qat.DesiredSize.Height));
        }

        if (ribbon.TitleHost is { } titleHost)
        {
            ArrangeTitle(titleHost, startContextualTabX, Math.Max(endContextualTabX, qatDesiredWidth), qatDesiredWidth);
        }

        return finalSize;
    }

    /// <summary>Measures the quick access toolbar in the space left of the groups, leaving the title its minimum width where that is possible.</summary>
    /// <param name="qat">The quick access toolbar.</param>
    /// <param name="titleHost">The title.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="startContextualTabX">Where the first group starts.</param>
    /// <param name="endContextualTabX">Where the last group ends.</param>
    /// <returns>The width the toolbar takes.</returns>
    private static double MeasureQuickAccessToolBar(FrameworkElement qat, FrameworkElement titleHost, Size availableSize, double startContextualTabX, double endContextualTabX)
    {
        var rightSpace = availableSize.Width - endContextualTabX;

        // The title gets its minimum width when there is no room for it at the right, or when there are no groups, which leaves the whole width to the right.
        // Leave the minimum width of the title to the left of the groups, else give the toolbar the space from the left end to the first group.
        var leaveRoomForTitle = (DoubleUtil.LessThan(rightSpace, titleHost.MinWidth) || DoubleUtil.GreaterThan(startContextualTabX, endContextualTabX))
            && DoubleUtil.GreaterThan(startContextualTabX, titleHost.MinWidth);
        var availableToQat = leaveRoomForTitle ? startContextualTabX - titleHost.MinWidth : startContextualTabX;

        // The space can be negative while the transforms are invalid after an invalid arrange; it is none then, and a later validation fixes it.
        qat.Measure(new(Math.Max(availableToQat, 0), availableSize.Height));
        return qat.DesiredSize.Width;
    }

    /// <summary>
    /// Measures the title: in the space left of the groups when it fits there entirely, else in the larger of the spaces to the left and to the right of the groups.
    /// </summary>
    /// <param name="titleHost">The title.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="startContextualTabX">Where the first group starts.</param>
    /// <param name="endContextualTabX">Where the last group ends, or where the toolbar ends when that is further.</param>
    /// <param name="availableToQat">The width the toolbar takes.</param>
    private static void MeasureTitle(FrameworkElement titleHost, Size availableSize, double startContextualTabX, double endContextualTabX, double availableToQat)
    {
        var rightSpace = availableSize.Width - endContextualTabX;
        var leftSpace = startContextualTabX - availableToQat;

        // Measure the title in its full size first, to see whether it fits entirely to the left.
        titleHost.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var availableToTitle = DoubleUtil.LessThanOrClose(titleHost.DesiredSize.Width, leftSpace) ? leftSpace : Math.Max(leftSpace, rightSpace);

        // The space can be negative while the transforms are invalid after an invalid arrange; it is none then.
        titleHost.Measure(new(Math.Max(availableToTitle, 0), availableSize.Height));
    }

    /// <summary>Arranges the title between the toolbar and the groups when it fits there entirely, else to the right of the groups.</summary>
    /// <param name="titleHost">The title.</param>
    /// <param name="startContextualTabX">Where the first group starts.</param>
    /// <param name="endContextualTabX">Where the last group ends, or where the toolbar ends when that is further.</param>
    /// <param name="qatDesiredWidth">The width of the toolbar.</param>
    private static void ArrangeTitle(UIElement titleHost, double startContextualTabX, double endContextualTabX, double qatDesiredWidth)
    {
        var width = titleHost.DesiredSize.Width;
        var height = titleHost.DesiredSize.Height;
        var leftSpace = startContextualTabX - qatDesiredWidth;
        var x = DoubleUtil.LessThanOrClose(width, leftSpace) ? qatDesiredWidth : endContextualTabX;
        titleHost.Arrange(new(x, 0.0, width, height));
    }

    /// <summary>Measures the headers of the contextual tab groups in the space from the first group to the end of the last.</summary>
    /// <param name="groupHeaderItemsControl">The items control of the group headers.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="desiredSize">The size of the panel, to which the headers add.</param>
    /// <param name="startContextualTabX">Receives where the first group starts; the width of the panel when there is none.</param>
    /// <param name="endContextualTabX">Receives where the last group ends; zero when there is none.</param>
    private void MeasureGroups(RibbonContextualTabGroupItemsControl groupHeaderItemsControl, Size availableSize, ref Size desiredSize, out double startContextualTabX, out double endContextualTabX)
    {
        startContextualTabX = availableSize.Width;
        endContextualTabX = 0.0;

        // A measure first makes sure the containers are generated, as the first and the last group are needed.
        if (groupHeaderItemsControl.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            groupHeaderItemsControl.Measure(availableSize);
        }

        if (groupHeaderItemsControl.FirstContextualTabHeader is { } firstContextualTab)
        {
            startContextualTabX = Math.Min(CalculateContextualTabGroupStartX(firstContextualTab), availableSize.Width);
        }

        if (groupHeaderItemsControl.LastContextualTabHeader is { } lastContextualTab)
        {
            endContextualTabX = Math.Min(CalculateContextualTabGroupEndX(lastContextualTab), availableSize.Width);
        }

        groupHeaderItemsControl.Measure(new(Math.Max(endContextualTabX - startContextualTabX, 0), availableSize.Height));
        desiredSize.Width += groupHeaderItemsControl.DesiredSize.Width;
        desiredSize.Height = Math.Max(desiredSize.Height, groupHeaderItemsControl.DesiredSize.Height);
    }

    /// <summary>Finds where the headers of the tabs of a group start, in the coordinates of the panel.</summary>
    /// <param name="groupHeader">The group.</param>
    /// <returns>The position; zero when the group has no visible tab, or the tab has no header.</returns>
    private double CalculateContextualTabGroupStartX(RibbonContextualTabGroup groupHeader)
    {
        // A visible group can have some tabs collapsed, so the group starts at its first visible tab.
        if (groupHeader.FirstVisibleTab?.RibbonTabHeader is not { } tabHeader || Ribbon is not { } ribbon)
        {
            return 0.0;
        }

        var transformTabHeaderToRibbon = tabHeader.TransformToAncestor(ribbon);
        var transformRibbonToTitlePanel = ribbon.TransformToDescendant(this);
        var point = transformRibbonToTitlePanel.Transform(transformTabHeaderToRibbon.Transform(default));

        // The margin of the header is not part of the group.
        return point.X - tabHeader.Margin.Left;
    }

    /// <summary>Finds where the headers of the tabs of a group end, in the coordinates of the panel.</summary>
    /// <param name="groupHeader">The group.</param>
    /// <returns>The position.</returns>
    private double CalculateContextualTabGroupEndX(RibbonContextualTabGroup groupHeader)
    {
        var endX = CalculateContextualTabGroupStartX(groupHeader);
        foreach (var tab in groupHeader.Tabs)
        {
            if (tab.Visibility == Visibility.Visible && tab.RibbonTabHeader is { } tabHeader)
            {
                endX += tabHeader.DesiredSize.Width;
            }
        }

        return endX;
    }
}
