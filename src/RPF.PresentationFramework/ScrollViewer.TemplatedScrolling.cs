// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>
/// Scrolls the content of a scroll viewer that has a control template: the scroll content presenter in the template does the
/// scrolling, and the viewer takes its extent, its viewport and its offsets from that presenter, as in WPF.
/// </content>
public partial class ScrollViewer
{
    /// <summary>The most measure passes a template gets while the scroll bars it shows settle.</summary>
    private const int TemplateMeasurePassLimit = 3;

    /// <summary>Makes a presenter of the template the one that scrolls the content of this viewer.</summary>
    /// <param name="info">The presenter.</param>
    internal void AttachScrollInfo(IScrollInfo info)
    {
        ScrollInfo = info;
        info.ScrollOwner = this;
        UpdateScrollInfoCapabilities(info);
    }

    /// <summary>Registers the scroll bar and component commands a scroll viewer answers, so that a part of its template can scroll it.</summary>
    private static void RegisterScrollCommands()
    {
        RegisterScrollCommand(ScrollBar.LineUpCommand, static viewer => viewer.LineUp());
        RegisterScrollCommand(ScrollBar.LineDownCommand, static viewer => viewer.LineDown());
        RegisterScrollCommand(ScrollBar.LineLeftCommand, static viewer => viewer.LineLeft());
        RegisterScrollCommand(ScrollBar.LineRightCommand, static viewer => viewer.LineRight());
        RegisterScrollCommand(ScrollBar.PageUpCommand, static viewer => viewer.PageUp());
        RegisterScrollCommand(ScrollBar.PageDownCommand, static viewer => viewer.PageDown());
        RegisterScrollCommand(ScrollBar.PageLeftCommand, static viewer => viewer.PageLeft());
        RegisterScrollCommand(ScrollBar.PageRightCommand, static viewer => viewer.PageRight());
        RegisterScrollCommand(ScrollBar.ScrollToEndCommand, static viewer => viewer.ScrollToEnd());
        RegisterScrollCommand(ScrollBar.ScrollToHomeCommand, static viewer => viewer.ScrollToHome());
        RegisterScrollCommand(ScrollBar.ScrollToTopCommand, static viewer => viewer.ScrollToTop());
        RegisterScrollCommand(ScrollBar.ScrollToBottomCommand, static viewer => viewer.ScrollToBottom());
        RegisterScrollCommand(ScrollBar.ScrollToLeftEndCommand, static viewer => viewer.ScrollToLeftEnd());
        RegisterScrollCommand(ScrollBar.ScrollToRightEndCommand, static viewer => viewer.ScrollToRightEnd());
        RegisterScrollCommand(ComponentCommands.ScrollPageUp, static viewer => viewer.PageUp());
        RegisterScrollCommand(ComponentCommands.ScrollPageDown, static viewer => viewer.PageDown());
        RegisterScrollCommand(ComponentCommands.ScrollPageLeft, static viewer => viewer.PageLeft());
        RegisterScrollCommand(ComponentCommands.ScrollPageRight, static viewer => viewer.PageRight());
        RegisterOffsetCommand(ScrollBar.ScrollToHorizontalOffsetCommand, static (viewer, offset) => viewer.ScrollToHorizontalOffset(offset));
        RegisterOffsetCommand(ScrollBar.ScrollToVerticalOffsetCommand, static (viewer, offset) => viewer.ScrollToVerticalOffset(offset));
        RegisterOffsetCommand(ScrollBar.DeferScrollToHorizontalOffsetCommand, static (viewer, offset) => viewer.ScrollToHorizontalOffset(offset));
        RegisterOffsetCommand(ScrollBar.DeferScrollToVerticalOffsetCommand, static (viewer, offset) => viewer.ScrollToVerticalOffset(offset));
    }

    /// <summary>Registers a class command that scrolls the viewer.</summary>
    /// <param name="command">The command.</param>
    /// <param name="scroll">Scrolls the viewer.</param>
    private static void RegisterScrollCommand(RoutedCommand command, Action<ScrollViewer> scroll) =>
        CommandManager.RegisterClassCommandBinding(typeof(ScrollViewer), new(command, (sender, _) => scroll((ScrollViewer)sender)));

    /// <summary>Registers a class command that scrolls the viewer to the offset in its parameter.</summary>
    /// <param name="command">The command.</param>
    /// <param name="scroll">Scrolls the viewer to an offset.</param>
    private static void RegisterOffsetCommand(RoutedCommand command, Action<ScrollViewer, double> scroll) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(ScrollViewer),
            new(command, (sender, e) =>
            {
                if (e.Parameter is not double offset || double.IsNaN(offset))
                {
                    return;
                }

                scroll((ScrollViewer)sender, offset);
            }));

    /// <summary>Tells whether a scroll bar is shown for an axis.</summary>
    /// <param name="policy">The scroll bar visibility of the axis.</param>
    /// <param name="extent">The extent of the content along the axis.</param>
    /// <param name="viewport">The viewport along the axis.</param>
    /// <returns>Whether the scroll bar is shown.</returns>
    private static bool ShowsScrollBar(ScrollBarVisibility policy, double extent, double viewport) =>
        policy == ScrollBarVisibility.Visible || (policy == ScrollBarVisibility.Auto && extent > viewport);

    /// <summary>Tells the presenter of the template, when it is known, along which axes the content may scroll before the template is measured.</summary>
    private void PrepareTemplateMeasure()
    {
        if (ScrollInfo is not { } info)
        {
            return;
        }

        UpdateScrollInfoCapabilities(info);
    }

    /// <summary>Tells the presenter along which axes the viewer lets the content scroll.</summary>
    /// <param name="info">The presenter.</param>
    private void UpdateScrollInfoCapabilities(IScrollInfo info)
    {
        info.CanHorizontallyScroll = HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;
        info.CanVerticallyScroll = VerticalScrollBarVisibility != ScrollBarVisibility.Disabled;
    }

    /// <summary>Takes the extent, the viewport and the offsets from the presenter of the template and reports a scroll change.</summary>
    /// <returns>Whether a scroll bar appeared or went, which changes the layout of the template.</returns>
    private bool SyncScrollInfo()
    {
        if (Template is null || ScrollInfo is not { } info)
        {
            return false;
        }

        var horizontal = ShowsScrollBar(HorizontalScrollBarVisibility, info.ExtentWidth, info.ViewportWidth);
        var vertical = ShowsScrollBar(VerticalScrollBarVisibility, info.ExtentHeight, info.ViewportHeight);
        var changed = (ComputedHorizontalScrollBarVisibility == Visibility.Visible) != horizontal ||
            (ComputedVerticalScrollBarVisibility == Visibility.Visible) != vertical;
        SetValue(ExtentWidthPropertyKey, info.ExtentWidth);
        SetValue(ExtentHeightPropertyKey, info.ExtentHeight);
        SetValue(ViewportWidthPropertyKey, info.ViewportWidth);
        SetValue(ViewportHeightPropertyKey, info.ViewportHeight);
        SetValue(ScrollableWidthPropertyKey, ScrollableLength(info.ExtentWidth, info.ViewportWidth, HorizontalScrollBarVisibility));
        SetValue(ScrollableHeightPropertyKey, ScrollableLength(info.ExtentHeight, info.ViewportHeight, VerticalScrollBarVisibility));
        SetValue(ComputedHorizontalScrollBarVisibilityPropertyKey, horizontal ? Visibility.Visible : Visibility.Collapsed);
        SetValue(ComputedVerticalScrollBarVisibilityPropertyKey, vertical ? Visibility.Visible : Visibility.Collapsed);
        SetValue(HorizontalOffsetPropertyKey, info.HorizontalOffset);
        SetValue(VerticalOffsetPropertyKey, info.VerticalOffset);
        NotifyScrollMetrics();
        return changed;
    }
}
