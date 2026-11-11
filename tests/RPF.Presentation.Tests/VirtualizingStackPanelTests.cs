// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the virtualizing panel attached properties, the virtualizing stack panel and the scroll content presenter.</summary>
public sealed class VirtualizingStackPanelTests
{
    /// <summary>The number of children created for scrolling tests.</summary>
    private const int ChildCount = 5;

    /// <summary>The height and width of each child.</summary>
    private const double ChildExtent = 10;

    /// <summary>The viewport length that holds two whole children.</summary>
    private const double ViewportLength = 25;

    /// <summary>The offset requested beyond the scrollable range.</summary>
    private const double OutOfRange = 100;

    /// <summary>A fractional item offset.</summary>
    private const double FractionalOffset = 1.7;

    /// <summary>The offset that remains after flooring the fractional offset.</summary>
    private const double FlooredOffset = 1;

    /// <summary>The number of children in view.</summary>
    private const double ViewportItems = 2;

    /// <summary>The farthest item offset.</summary>
    private const double MaximumItemOffset = 3;

    /// <summary>The length of the whole stack.</summary>
    private const double StackLength = 50;

    /// <summary>The farthest pixel offset.</summary>
    private const double MaximumPixelOffset = 25;

    /// <summary>The number of items moved by a mouse wheel step.</summary>
    private const double WheelItems = 3;

    /// <summary>An invalid negative cache size.</summary>
    private const double NegativeCache = -1;

    /// <summary>The index beyond the children.</summary>
    private const int BadIndex = 99;

    /// <summary>Verifies the virtualization attached properties expose the WPF defaults.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AttachedPropertiesExposeDefaults()
    {
        var element = new StackPanel();

        await Assert.That(VirtualizingPanel.GetIsVirtualizing(element)).IsTrue();
        await Assert.That(VirtualizingPanel.GetVirtualizationMode(element)).IsEqualTo(VirtualizationMode.Standard);
        await Assert.That(VirtualizingPanel.GetIsVirtualizingWhenGrouping(element)).IsFalse();
        await Assert.That(VirtualizingPanel.GetScrollUnit(element)).IsEqualTo(ScrollUnit.Item);
        await Assert.That(VirtualizingPanel.GetCacheLengthUnit(element)).IsEqualTo(VirtualizationCacheLengthUnit.Page);
        await Assert.That(VirtualizingPanel.GetIsContainerVirtualizable(element)).IsTrue();
    }

    /// <summary>Verifies grouping virtualization follows the virtualizing flag and cache lengths are validated.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AttachedPropertiesCoerceAndValidate()
    {
        var element = new StackPanel();
        VirtualizingPanel.SetIsVirtualizing(element, false);
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(element, true);

        await Assert.That(VirtualizingPanel.GetIsVirtualizingWhenGrouping(element)).IsFalse();
        await Assert.That(() => VirtualizingPanel.SetCacheLength(element, new(NegativeCache))).Throws<ArgumentException>();
    }

    /// <summary>Verifies item scrolling counts children, floors offsets and coerces to the scrollable range.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ItemScrollingCountsChildren()
    {
        var panel = CreatePanel();

        await Assert.That(panel.ExtentHeight).IsEqualTo(ChildCount);
        await Assert.That(panel.ViewportHeight).IsEqualTo(ViewportItems);

        panel.SetVerticalOffset(FractionalOffset);
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(FlooredOffset);

        panel.LineDown();
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(ViewportItems);

        panel.SetVerticalOffset(OutOfRange);
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(MaximumItemOffset);

        panel.MouseWheelUp();
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(MaximumItemOffset - WheelItems);
        await Assert.That(() => panel.SetVerticalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies pixel scrolling uses lengths and the first visible child moves with the offset.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PixelScrollingCountsLengths()
    {
        var panel = CreatePanel();
        VirtualizingPanel.SetScrollUnit(panel, ScrollUnit.Pixel);
        Layout(panel);

        await Assert.That(panel.ExtentHeight).IsEqualTo(StackLength);
        await Assert.That(panel.ViewportHeight).IsEqualTo(ViewportLength);

        panel.SetVerticalOffset(OutOfRange);
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(MaximumPixelOffset);
        await Assert.That(panel.Children[0].Bounds.Y).IsEqualTo(-MaximumPixelOffset);
    }

    /// <summary>Verifies item offsets shift the first arranged child.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ItemOffsetShiftsArrangedChildren()
    {
        var panel = CreatePanel();
        panel.SetVerticalOffset(ViewportItems);
        Layout(panel);

        await Assert.That(panel.Children[0].Bounds.Y).IsEqualTo(-ViewportItems * ChildExtent);
        await Assert.That(panel.Children[(int)ViewportItems].Bounds.Y).IsEqualTo(0);
        await Assert.That(panel.GetItemOffset(panel.Children[(int)ViewportItems])).IsEqualTo(ViewportItems);
    }

    /// <summary>Verifies reveal operations scroll to the requested child and report invalid indexes.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RevealOperationsScrollToChild()
    {
        var panel = CreatePanel();
        var last = panel.Children[ChildCount - 1];

        var visible = panel.MakeVisible(last, new(0, 0, ChildExtent, ChildExtent));
        Layout(panel);

        await Assert.That(panel.VerticalOffset).IsEqualTo(MaximumItemOffset);
        await Assert.That(visible).IsEqualTo(new(0, 0, ChildExtent, ChildExtent));

        panel.BringIndexIntoViewPublic(0);
        Layout(panel);
        await Assert.That(panel.VerticalOffset).IsEqualTo(0);
        await Assert.That(() => panel.BringIndexIntoViewPublic(BadIndex)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => panel.BringIndexIntoViewPublic(-1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the clean-up event handlers can be attached to an element.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CleanUpHandlersRequireArguments()
    {
        var element = new StackPanel();
        CleanUpVirtualizedItemEventHandler handler = static (_, _) => { };

        VirtualizingStackPanel.AddCleanUpVirtualizedItemHandler(element, handler);
        VirtualizingStackPanel.RemoveCleanUpVirtualizedItemHandler(element, handler);

        await Assert.That(() => VirtualizingStackPanel.AddCleanUpVirtualizedItemHandler(null!, handler)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the scroll content presenter scrolls physically and validates offsets.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ScrollContentPresenterScrollsPhysically()
    {
        var presenter = new ScrollContentPresenter { CanVerticallyScroll = true, Content = new StackPanel() };
        presenter.Measure(new(ViewportLength, ViewportLength));
        presenter.Arrange(new(0, 0, ViewportLength, ViewportLength));

        await Assert.That(presenter.CanContentScroll).IsFalse();
        await Assert.That(presenter.VerticalOffset).IsEqualTo(0);
        await Assert.That(() => presenter.SetVerticalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the scroll content presenter delegates to scrollable content when content scrolling is enabled.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ScrollContentPresenterDelegatesToScrollableContent()
    {
        var panel = CreatePanel();
        var presenter = new ScrollContentPresenter { CanContentScroll = true, Content = panel };

        presenter.SetVerticalOffset(ViewportItems);
        Layout(panel);

        await Assert.That(presenter.ExtentHeight).IsEqualTo(ChildCount);
        await Assert.That(presenter.VerticalOffset).IsEqualTo(ViewportItems);
    }

    /// <summary>Creates a measured vertical panel that scrolls vertically.</summary>
    /// <returns>The panel.</returns>
    private static VirtualizingStackPanel CreatePanel()
    {
        var panel = new VirtualizingStackPanel { CanVerticallyScroll = true };
        for (var index = 0; index < ChildCount; index++)
        {
            _ = panel.Children.Add(new Box());
        }

        Layout(panel);
        return panel;
    }

    /// <summary>Measures and arranges a panel in a fixed viewport.</summary>
    /// <param name="panel">The panel to lay out.</param>
    private static void Layout(VirtualizingStackPanel panel)
    {
        panel.Measure(new(ViewportLength, ViewportLength));
        panel.Arrange(new(0, 0, ViewportLength, ViewportLength));
    }

    /// <summary>Provides a fixed-size child.</summary>
    private sealed class Box : UIElement
    {
        /// <summary>Measures to the fixed size.</summary>
        /// <param name="availableSize">The available size.</param>
        /// <returns>The fixed size.</returns>
        protected override Size MeasureCore(Size availableSize) => new(ChildExtent, ChildExtent);

        /// <summary>Accepts the final size.</summary>
        /// <param name="finalSize">The final size.</param>
        protected override void ArrangeCore(Size finalSize)
        {
        }
    }
}
