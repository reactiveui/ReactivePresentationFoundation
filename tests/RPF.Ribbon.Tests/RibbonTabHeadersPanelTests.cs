// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel of the tab headers: its layout, how it makes the headers fit and its horizontal scrolling.</summary>
[NotInParallel]
public sealed class RibbonTabHeadersPanelTests
{
    /// <summary>The width of a header child of the panel in the tests of the layout.</summary>
    private const double ChildWidth = 100;

    /// <summary>The height of a header child of the panel in the tests of the layout.</summary>
    private const double ChildHeight = 20;

    /// <summary>The padding on each side of a header.</summary>
    private const double SidePadding = 9;

    /// <summary>The narrowest width a header is clipped to.</summary>
    private const double MinimumWidth = 30;

    /// <summary>The width of the panel in the tests that scroll.</summary>
    private const double ViewportWidth = 150;

    /// <summary>The number of headers in the tests that scroll.</summary>
    private const int HeaderCount = 3;

    /// <summary>The number of headers that do not fit the panel even when they are clipped to the least width.</summary>
    private const int ManyHeaders = 10;

    /// <summary>The width of the window the panel is shown in.</summary>
    private const double Width = 800;

    /// <summary>The height of the panel in the tests of the layout.</summary>
    private const double PanelHeight = 40;

    /// <summary>The distance a line of scrolling moves by.</summary>
    private const double Line = 16;

    /// <summary>The factor that makes the width ample.</summary>
    private const double Doubled = 2;

    /// <summary>The number of letters of a long header.</summary>
    private const int Letters = 20;

    /// <summary>Verifies the panel has the properties of WPF and supports only horizontal scrolling.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollsHorizontallyOnly() => OnFreshThread(static async () =>
    {
            var panel = new RibbonTabHeadersPanel { CanVerticallyScroll = true, CanHorizontallyScroll = false };
            panel.SetVerticalOffset(1);
            panel.LineUp();
            panel.LineDown();
            panel.PageUp();
            panel.PageDown();
            panel.PageLeft();
            panel.PageRight();
            panel.MouseWheelUp();
            panel.MouseWheelDown();
            panel.MouseWheelLeft();
            panel.MouseWheelRight();

            await Assert.That(RibbonTabHeadersPanel.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
            await Assert.That(panel.CanVerticallyScroll).IsFalse();
            await Assert.That(panel.CanHorizontallyScroll).IsTrue();
            await Assert.That((panel.ExtentHeight, panel.VerticalOffset, panel.ViewportHeight)).IsEqualTo((0.0, 0.0, 0.0));
            await Assert.That((panel.ExtentWidth, panel.HorizontalOffset, panel.ViewportWidth)).IsEqualTo((0.0, 0.0, 0.0));
            await Assert.That(panel.Ribbon).IsNull();
            await Assert.That(Catch(() => panel.SetHorizontalOffset(double.NaN))).IsTypeOf<ArgumentOutOfRangeException>();
    });

    /// <summary>Verifies the headers are arranged next to each other at the bottom of the panel in the order of the tabs, and the ribbon learns the order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ArrangesTheHeadersNextToEachOther() => OnFreshThread(static async () =>
    {
            using var scene = Create(new RibbonTab { Header = "Home" }, new RibbonTab { Header = "Insert" }, new RibbonTab { Header = "View" });
            var panel = (RibbonTabHeadersPanel)VisualTreeHelper.GetParent(scene.HeaderAt(0)!)!;
            List<Rect> rects = [];
            var widths = 0.0;
            for (var i = 0; i < HeaderCount; i++)
            {
                var header = scene.HeaderAt(i)!;
                var offset = VisualTreeHelper.GetOffset(header);
                rects.Add(new(offset.X, offset.Y, header.RenderSize.Width, header.RenderSize.Height));
                widths += header.DesiredSize.Width;
            }

            var bottom = panel.RenderSize.Height;
            var byIndex = GetInternal<Dictionary<int, int>>(scene.Ribbon, "TabIndexToDisplayIndexMap");
            var byDisplay = GetInternal<Dictionary<int, int>>(scene.Ribbon, "TabDisplayIndexToIndexMap");
            var spaceAvailable = GetInternal<double>(panel, "SpaceAvailable");

            await Assert.That(rects[0].X).IsEqualTo(0.0);
            await Assert.That(rects[1].X).IsEqualTo(rects[0].Right);
            await Assert.That(rects[2].X).IsEqualTo(rects[1].Right);
            await Assert.That(rects[0].Bottom).IsEqualTo(bottom);
            await Assert.That(byIndex.Count).IsEqualTo(HeaderCount);
            await Assert.That(byIndex[HeaderCount - 1]).IsEqualTo(HeaderCount - 1);
            await Assert.That(byDisplay[1]).IsEqualTo(1);
            await Assert.That(panel.ExtentWidth).IsEqualTo(widths);
            await Assert.That(spaceAvailable).IsGreaterThan(0.0);
    });

    /// <summary>Verifies a header that is not visible takes no room, and the others move together.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task InvisibleHeadersTakeNoRoom() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = "Home" };
            using var scene = Create(first, new RibbonTab { Header = "Insert" });
            var visible = VisualTreeHelper.GetOffset(scene.HeaderAt(1)!).X;
            first.Visibility = Visibility.Collapsed;
            scene.Layout();
            var moved = VisualTreeHelper.GetOffset(scene.HeaderAt(1)!).X;
            var map = GetInternal<Dictionary<int, int>>(scene.Ribbon, "TabIndexToDisplayIndexMap");

            await Assert.That(visible).IsGreaterThan(0.0);
            await Assert.That(moved).IsEqualTo(0.0);
            await Assert.That(map.ContainsKey(0)).IsFalse();
            await Assert.That(map[1]).IsEqualTo(0);
    });

    /// <summary>Verifies the padding of the headers is reduced, then the headers are clipped to a common width, as the width is not enough.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ReducesThePaddingThenClipsTheHeaders() => OnFreshThread(static async () =>
    {
            var first = new RibbonTabHeader { Content = new string('a', Letters) };
            var second = new RibbonTabHeader { Content = new string('b', Letters) };
            var (window, _) = ShowHeaders(Width, PanelHeight, first, second);
            var natural = first.DesiredSize.Width;
            var padding = first.Padding;
            var total = natural + second.DesiredSize.Width;
            window.Width = total + SidePadding;
            window.UpdateLayout();
            var roomy = (first.Padding, first.DesiredSize.Width);
            window.Width = total - SidePadding;
            window.UpdateLayout();
            var squeezed = (first.Padding.Left, first.DesiredSize.Width);
            window.Width = MinimumWidth;
            window.UpdateLayout();
            var clipped = first.DesiredSize.Width;
            window.Width = Width;
            window.UpdateLayout();
            var restored = first.Padding;
            window.Close();

            await Assert.That(roomy.Padding).IsEqualTo(padding);
            await Assert.That(squeezed.Left).IsLessThan(SidePadding);
            await Assert.That(clipped).IsLessThan(natural);
            await Assert.That(restored).IsEqualTo(padding);
    });

    /// <summary>Verifies the panel scrolls: the offset is limited by the extent and the viewport, and a line moves by sixteen units.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollsByLinesAndKeepsTheOffsetInRange() => OnFreshThread(static async () =>
    {
            var children = new UIElement[ManyHeaders];
            for (var i = 0; i < ManyHeaders; i++)
            {
                children[i] = new FixedHeader(ChildWidth, ChildHeight);
            }

            var (window, panel) = ShowHeaders(ViewportWidth, PanelHeight, children);
            var owner = new ScrollViewer();
            panel.ScrollOwner = owner;
            window.UpdateLayout();
            panel.InvalidateMeasure();
            window.UpdateLayout();
            var sizes = (Extent: panel.ExtentWidth, Viewport: panel.ViewportWidth);
            panel.LineRight();
            var line = panel.HorizontalOffset;
            panel.SetHorizontalOffset(ManyHeaders * MinimumWidth);
            window.UpdateLayout();
            var coerced = panel.HorizontalOffset;
            panel.LineLeft();
            var back = panel.HorizontalOffset;
            window.Close();

            await Assert.That(sizes.Extent).IsEqualTo(ManyHeaders * MinimumWidth);
            await Assert.That(sizes.Viewport).IsEqualTo(ViewportWidth);
            await Assert.That(line).IsEqualTo(Line);
            await Assert.That(coerced).IsEqualTo((ManyHeaders * MinimumWidth) - ViewportWidth);
            await Assert.That(back).IsEqualTo(coerced - Line);
            await Assert.That(panel.ScrollOwner).IsSameReferenceAs(owner);
    });

    /// <summary>Verifies a descendant is made visible with the least scrolling, and nothing is scrolled for what is not a descendant.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task MakesAChildVisible() => OnFreshThread(static async () =>
    {
            var last = new FixedHeader(ChildWidth, ChildHeight);
            var (window, panel) = ShowHeaders(ViewportWidth, PanelHeight, ManyFixedHeaders(last));
            var visible = panel.MakeVisible(last, new(0, 0, ChildWidth, ChildHeight));
            window.UpdateLayout();
            var offset = panel.HorizontalOffset;
            var none = panel.MakeVisible(new Button(), new(0, 0, 1, 1));
            var self = panel.MakeVisible(panel, new(0, 0, 1, 1));
            var empty = panel.MakeVisible(last, Rect.Empty);
            var nothing = panel.MakeVisible(null!, new(0, 0, 1, 1));
            window.Close();

            await Assert.That(offset).IsEqualTo((ManyHeaders * MinimumWidth) - ViewportWidth);
            await Assert.That(visible.IsEmpty).IsFalse();
            await Assert.That(none).IsEqualTo(Rect.Empty);
            await Assert.That(self).IsEqualTo(Rect.Empty);
            await Assert.That(empty).IsEqualTo(Rect.Empty);
            await Assert.That(nothing).IsEqualTo(Rect.Empty);
    });

    /// <summary>Creates fixed elements that are too many to fit, with a last one.</summary>
    /// <param name="last">The last element.</param>
    /// <returns>The elements.</returns>
    private static UIElement[] ManyFixedHeaders(UIElement last)
    {
        var children = new UIElement[ManyHeaders];
        for (var i = 0; i < ManyHeaders - 1; i++)
        {
            children[i] = new FixedHeader(ChildWidth, ChildHeight);
        }

        children[ManyHeaders - 1] = last;
        return children;
    }

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception; null when there was none.</returns>
    private static ArgumentException? Catch(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (ArgumentException exception)
        {
            return exception;
        }
    }

    /// <summary>An element of a fixed size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private sealed class FixedHeader(double width, double height) : FrameworkElement
    {
        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => new(width, height);
    }
}
