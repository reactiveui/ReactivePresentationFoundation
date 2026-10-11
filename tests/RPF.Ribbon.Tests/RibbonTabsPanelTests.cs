// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel of the tabs: every tab gets the whole space, and the panel scrolls horizontally.</summary>
[NotInParallel]
public sealed class RibbonTabsPanelTests
{
    /// <summary>The width of the smaller tab.</summary>
    private const double SmallWidth = 50;

    /// <summary>The height of the smaller tab.</summary>
    private const double SmallHeight = 30;

    /// <summary>The width of the larger tab.</summary>
    private const double LargeWidth = 80;

    /// <summary>The height of the larger tab.</summary>
    private const double LargeHeight = 20;

    /// <summary>The width of the space the panel is arranged in.</summary>
    private const double FinalWidth = 200;

    /// <summary>The height of the space the panel is arranged in.</summary>
    private const double FinalHeight = 100;

    /// <summary>The distance a line of scrolling moves by.</summary>
    private const double Line = 16;

    /// <summary>The offset the panel is scrolled to.</summary>
    private const double Offset = 30;

    /// <summary>Verifies the panel is as large as the largest width and the largest height of its tabs, and arranges every tab over the whole space.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task EveryTabGetsTheWholeSpace() => OnFreshThread(static async () =>
    {
            var panel = new RibbonTabsPanel();
            var small = new Fixed(SmallWidth, SmallHeight);
            var large = new Fixed(LargeWidth, LargeHeight);
            _ = panel.Children.Add(small);
            _ = panel.Children.Add(large);
            panel.Measure(new(FinalWidth, FinalHeight));
            panel.Arrange(new(0, 0, FinalWidth, FinalHeight));
            var desired = panel.DesiredSize;
            var sizes = (small.RenderSize, large.RenderSize);
            var offsets = (VisualTreeHelper.GetOffset(small), VisualTreeHelper.GetOffset(large));

            Size expected = new(LargeWidth, SmallHeight);
            Size filled = new(FinalWidth, FinalHeight);

            await Assert.That(desired).IsEqualTo(expected);
            await Assert.That(sizes).IsEqualTo((filled, filled));
            await Assert.That(offsets).IsEqualTo((default(Vector), default(Vector)));
    });

    /// <summary>Verifies the panel scrolls horizontally by lines and ignores every other kind of scrolling.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollsHorizontallyByLines() => OnFreshThread(static async () =>
    {
            var panel = new RibbonTabsPanel { CanVerticallyScroll = true, CanHorizontallyScroll = false };
            var owner = new ScrollViewer();
            panel.ScrollOwner = owner;
            panel.LineRight();
            var line = panel.HorizontalOffset;
            panel.SetHorizontalOffset(Offset);
            panel.LineLeft();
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
            panel.SetVerticalOffset(1);
            var offset = panel.HorizontalOffset;
            var thrown = Catch(() => panel.SetHorizontalOffset(double.NaN));

            await Assert.That(line).IsEqualTo(Line);
            await Assert.That(offset).IsEqualTo(Offset - Line);
            await Assert.That((panel.CanVerticallyScroll, panel.CanHorizontallyScroll)).IsEqualTo((false, true));
            await Assert.That((panel.ExtentHeight, panel.VerticalOffset, panel.ViewportHeight, panel.ExtentWidth, panel.ViewportWidth)).IsEqualTo((0.0, 0.0, 0.0, 0.0, 0.0));
            await Assert.That(panel.ScrollOwner).IsSameReferenceAs(owner);
            await Assert.That(thrown).IsTypeOf<ArgumentOutOfRangeException>();
    });

    /// <summary>Verifies a descendant is made visible by scrolling, and nothing is scrolled for what is not a descendant.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task MakesAChildVisible() => OnFreshThread(static async () =>
    {
            var panel = new RibbonTabsPanel();
            var child = new Fixed(SmallWidth, SmallHeight);
            _ = panel.Children.Add(child);
            panel.Measure(new(FinalWidth, FinalHeight));
            panel.Arrange(new(0, 0, FinalWidth, FinalHeight));
            var visible = panel.MakeVisible(child, new(0, 0, SmallWidth, SmallHeight));
            var none = panel.MakeVisible(new Button(), new(0, 0, 1, 1));
            var self = panel.MakeVisible(panel, new(0, 0, 1, 1));
            var empty = panel.MakeVisible(child, Rect.Empty);

            await Assert.That(visible.IsEmpty).IsFalse();
            await Assert.That(none).IsEqualTo(Rect.Empty);
            await Assert.That(self).IsEqualTo(Rect.Empty);
            await Assert.That(empty).IsEqualTo(Rect.Empty);
    });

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
    private sealed class Fixed(double width, double height) : FrameworkElement
    {
        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => new(width, height);
    }
}
