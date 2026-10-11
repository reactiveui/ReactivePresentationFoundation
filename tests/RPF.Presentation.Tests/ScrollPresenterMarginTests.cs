// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks that pixel scrolling applies content margins once.</summary>
public sealed class ScrollPresenterMarginTests
{
    /// <summary>The margin around the scrollable panel.</summary>
    private const double Margin = 16;

    /// <summary>The height that makes the panel scrollable.</summary>
    private const double ContentHeight = 400;

    /// <summary>The distance to scroll before returning home.</summary>
    private const double ScrollOffset = 24;

    /// <summary>Margins and their layout clip remain correct before and after scrolling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentMarginIsAppliedOnceAcrossScrolls()
    {
        var panel = new StackPanel { Margin = new(Margin) };
        _ = panel.Children.Add(new Border { Height = ContentHeight });
        var viewer = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        ScrollViewerTemplateTests.Layout(viewer);

        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin, Margin));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();

        viewer.ScrollToVerticalOffset(ScrollOffset);
        viewer.UpdateLayout();
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollOffset);
        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin, Margin - ScrollOffset));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();

        viewer.ScrollToHome();
        viewer.UpdateLayout();
        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin, Margin));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();
    }

    /// <summary>Scrolling both axes preserves the panel margin and its unclipped content slot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentMarginIsAppliedOnceWhenBothAxesScroll()
    {
        var panel = new StackPanel { Margin = new(Margin) };
        _ = panel.Children.Add(new Border { Width = ContentHeight, Height = ContentHeight });
        var viewer = new ScrollViewer
        {
            Content = panel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        ScrollViewerTemplateTests.Layout(viewer);

        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin, Margin));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();

        viewer.ScrollToHorizontalOffset(ScrollOffset);
        viewer.ScrollToVerticalOffset(ScrollOffset);
        viewer.UpdateLayout();
        await Assert.That((viewer.HorizontalOffset, viewer.VerticalOffset)).IsEqualTo((ScrollOffset, ScrollOffset));
        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin - ScrollOffset, Margin - ScrollOffset));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();

        viewer.ScrollToHome();
        viewer.UpdateLayout();
        await Assert.That(VisualTreeHelper.GetOffset(panel)).IsEqualTo(new(Margin, Margin));
        await Assert.That(LayoutInformation.GetLayoutClip(panel)).IsNull();
    }
}
