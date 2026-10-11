// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies native WrapPanel layout behavior.</summary>
public sealed class WrapPanelTests
{
    /// <summary>The line constraint used by the wrapping cases.</summary>
    private const double LineExtent = 100;

    /// <summary>The dimension used by children added during mutation checks.</summary>
    private const double MutationChildExtent = 1;

    /// <summary>Stores Origin.</summary>
    private const double Origin = 0;

    /// <summary>Stores ChildWidth10.</summary>
    private const double ChildWidth10 = 10;

    /// <summary>Stores ChildWidth15.</summary>
    private const double ChildWidth15 = 15;

    /// <summary>Stores ChildWidth20.</summary>
    private const double ChildWidth20 = 20;

    /// <summary>Stores ChildWidth30.</summary>
    private const double ChildWidth30 = 30;

    /// <summary>Stores ChildWidth50.</summary>
    private const double ChildWidth50 = 50;

    /// <summary>Stores ChildWidth60.</summary>
    private const double ChildWidth60 = 60;

    /// <summary>Stores ChildWidth120.</summary>
    private const double ChildWidth120 = 120;

    /// <summary>Stores ChildHeight8.</summary>
    private const double ChildHeight8 = 8;

    /// <summary>Stores ChildHeight10.</summary>
    private const double ChildHeight10 = 10;

    /// <summary>Stores ChildHeight15.</summary>
    private const double ChildHeight15 = 15;

    /// <summary>Stores ChildHeight20.</summary>
    private const double ChildHeight20 = 20;

    /// <summary>Stores ChildHeight30.</summary>
    private const double ChildHeight30 = 30;

    /// <summary>Stores ChildHeight50.</summary>
    private const double ChildHeight50 = 50;

    /// <summary>Stores ChildHeight60.</summary>
    private const double ChildHeight60 = 60;

    /// <summary>Stores ItemCellWidth.</summary>
    private const double ItemCellWidth = 40;

    /// <summary>Stores ItemCellHeight.</summary>
    private const double ItemCellHeight = 20;

    /// <summary>Stores MeasurementWidth.</summary>
    private const double MeasurementWidth = 90;

    /// <summary>Stores ArrangementHeight.</summary>
    private const double ArrangementHeight = 100;

    /// <summary>Stores ShortArrangementHeight.</summary>
    private const double ShortArrangementHeight = 40;

    /// <summary>Stores ExpectedHorizontalWidth.</summary>
    private const double ExpectedHorizontalWidth = 80;

    /// <summary>Stores ExpectedHorizontalHeight.</summary>
    private const double ExpectedHorizontalHeight = 50;

    /// <summary>Stores ExpectedVerticalWidth.</summary>
    private const double ExpectedVerticalWidth = 30;

    /// <summary>Stores ExpectedVerticalHeight.</summary>
    private const double ExpectedVerticalHeight = 80;

    /// <summary>Stores ExpectedOversizedHeight.</summary>
    private const double ExpectedOversizedHeight = 25;

    /// <summary>Stores ExpectedItemLayoutWidth.</summary>
    private const double ExpectedItemLayoutWidth = 80;

    /// <summary>Stores ExpectedItemLayoutHeight.</summary>
    private const double ExpectedItemLayoutHeight = 40;

    /// <summary>Stores MarginLeft.</summary>
    private const double MarginLeft = 2;

    /// <summary>Stores MarginTop.</summary>
    private const double MarginTop = 3;

    /// <summary>Stores MarginRight.</summary>
    private const double MarginRight = 4;

    /// <summary>Stores MarginBottom.</summary>
    private const double MarginBottom = 5;

    /// <summary>Stores ExpectedMarginWidth.</summary>
    private const double ExpectedMarginWidth = 26;

    /// <summary>Stores ExpectedMarginHeight.</summary>
    private const double ExpectedMarginHeight = 18;

    /// <summary>Stores ExpectedItemWidth.</summary>
    private const double ExpectedItemWidth = 12;

    /// <summary>Stores InvalidOrientationValue.</summary>
    private const int InvalidOrientationValue = 2;

    /// <summary>Verifies child collection changes during arrangement fail fast.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildCollectionMutationDuringArrangeThrows()
    {
        var panel = new WrapPanel();
        var child = new LayoutElement(new(ChildWidth20, ChildHeight10));
        _ = panel.Children.Add(child);
        panel.Measure(new(LineExtent, LineExtent));
        child.DuringArrange = () => panel.Children.Add(new LayoutElement(new(MutationChildExtent, MutationChildExtent)));
        await Assert.That(() => panel.Arrange(new(Origin, Origin, LineExtent, LineExtent))).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies child collection changes during layout fail fast.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildCollectionMutationDuringLayoutThrows()
    {
        var panel = new WrapPanel();
        var child = new LayoutElement(new(ChildWidth20, ChildHeight10));
        _ = panel.Children.Add(child);
        child.DuringMeasure = () => panel.Children.Add(new LayoutElement(new(MutationChildExtent, MutationChildExtent)));
        await Assert.That(() => panel.Measure(new(LineExtent, LineExtent))).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies child margins contribute to desired size and remain inside the arranged cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkElementMarginsAreIncludedInLineSize()
    {
        var panel = new WrapPanel();
        var child = new FrameworkLayoutElement(new(ChildWidth20, ChildHeight10))
        {
            Margin = new(MarginLeft, MarginTop, MarginRight, MarginBottom)
        };
        _ = panel.Children.Add(child);
        panel.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        panel.Arrange(new(Origin, Origin, ExpectedMarginWidth, ExpectedMarginHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ExpectedMarginWidth, ExpectedMarginHeight));
        await Assert.That(child.Bounds).IsEqualTo(new(MarginLeft, MarginTop, ChildWidth20, ChildHeight10));
    }

    /// <summary>Verifies horizontal children wrap after the last item that fits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HorizontalLayoutWrapsChildrenAndUsesLargestLineHeight()
    {
        var panel = new WrapPanel();
        var first = new LayoutElement(new(ChildWidth60, ChildHeight20));
        var second = new LayoutElement(new(ChildWidth50, ChildHeight30));
        var third = new LayoutElement(new(ChildWidth30, ChildHeight10));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(third);
        panel.Measure(new(LineExtent, double.PositiveInfinity));
        panel.Arrange(new(Origin, Origin, LineExtent, ArrangementHeight));
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ExpectedHorizontalWidth, ExpectedHorizontalHeight));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, ChildWidth60, ChildHeight20));
        await Assert.That(second.Bounds).IsEqualTo(new(Origin, ChildHeight20, ChildWidth50, ChildHeight30));
        await Assert.That(third.Bounds).IsEqualTo(new(ChildWidth50, ChildHeight20, ChildWidth30, ChildHeight30));
    }

    /// <summary>Verifies item dimensions control measurement and arranged child cells.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemDimensionsUseUniformChildCells()
    {
        var panel = new WrapPanel
        {
            ItemWidth = ItemCellWidth,
            ItemHeight = ItemCellHeight
        };
        var first = new LayoutElement(new(ChildWidth10, ChildHeight8));
        var second = new LayoutElement(new(ChildWidth10, ChildHeight8));
        var third = new LayoutElement(new(ChildWidth10, ChildHeight8));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(third);
        panel.Measure(new(MeasurementWidth, ArrangementHeight));
        panel.Arrange(new(Origin, Origin, MeasurementWidth, ArrangementHeight));
        await Assert.That(first.LastAvailableSize).IsEqualTo(new(ItemCellWidth, ItemCellHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ExpectedItemLayoutWidth, ExpectedItemLayoutHeight));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, ItemCellWidth, ItemCellHeight));
        await Assert.That(second.Bounds).IsEqualTo(new(ItemCellWidth, Origin, ItemCellWidth, ItemCellHeight));
        await Assert.That(third.Bounds).IsEqualTo(new(Origin, ItemCellHeight, ItemCellWidth, ItemCellHeight));
    }

    /// <summary>Verifies item dimensions reject invalid values but permit NaN and finite nonnegative values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemDimensionsValidateRequestedValues()
    {
        var panel = new WrapPanel
        {
            ItemWidth = Origin,
            ItemHeight = ExpectedItemWidth
        };
        await Assert.That(panel.ItemWidth).IsEqualTo(Origin);
        await Assert.That(panel.ItemHeight).IsEqualTo(ExpectedItemWidth);
        panel.ItemWidth = double.NaN;
        await Assert.That(double.IsNaN(panel.ItemWidth)).IsTrue();
        await Assert.That(() => panel.ItemWidth = -MutationChildExtent).Throws<ArgumentException>();
        await Assert.That(() => panel.ItemHeight = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => panel.ItemHeight = double.NegativeInfinity).Throws<ArgumentException>();
    }

    /// <summary>Verifies invalid orientations are rejected and valid orientations invalidate measurement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrientationValidatesAndInvalidatesMeasurement()
    {
        var panel = new WrapPanel();
        panel.Measure(new(LineExtent, LineExtent));
        panel.Orientation = Orientation.Vertical;
        await Assert.That(panel.IsMeasureValid).IsFalse();
        await Assert.That(() => panel.Orientation = (Orientation)InvalidOrientationValue).Throws<ArgumentException>();
    }

    /// <summary>Verifies an oversized child remains intact while the panel desired width clamps to its line constraint.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OversizedFirstItemStaysOnItsLine()
    {
        var panel = new WrapPanel();
        var first = new LayoutElement(new(ChildWidth120, ChildHeight10));
        var second = new LayoutElement(new(ChildWidth20, ChildHeight15));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        panel.Measure(new(LineExtent, double.PositiveInfinity));
        panel.Arrange(new(Origin, Origin, LineExtent, ShortArrangementHeight));

        // Native WPF clamps the panel's desired width to the line constraint while preserving the raw child bounds.
        await Assert.That(panel.DesiredSize).IsEqualTo(new(LineExtent, ExpectedOversizedHeight));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, ChildWidth120, ChildHeight10));
        await Assert.That(second.Bounds).IsEqualTo(new(Origin, ChildHeight10, ChildWidth20, ChildHeight15));
    }

    /// <summary>Verifies vertical children wrap along the height and advance by the widest column.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VerticalLayoutWrapsChildrenAndUsesLargestColumnWidth()
    {
        var panel = new WrapPanel
        {
            Orientation = Orientation.Vertical
        };
        var first = new LayoutElement(new(ChildWidth10, ChildHeight60));
        var second = new LayoutElement(new(ChildWidth20, ChildHeight50));
        var third = new LayoutElement(new(ChildWidth15, ChildHeight30));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(third);
        panel.Measure(new(double.PositiveInfinity, LineExtent));
        panel.Arrange(new(Origin, Origin, LineExtent, LineExtent));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ExpectedVerticalWidth, ExpectedVerticalHeight));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, ChildWidth10, ChildHeight60));
        await Assert.That(second.Bounds).IsEqualTo(new(ChildWidth10, Origin, ChildWidth20, ChildHeight50));
        await Assert.That(third.Bounds).IsEqualTo(new(ChildWidth10, ChildHeight50, ChildWidth20, ChildHeight30));
    }

    /// <summary>Provides a configurable desired size and captures the last measure constraint.</summary>
    /// <param name = "desiredSize">The desired child size.</param>
    private sealed class LayoutElement(Size desiredSize) : UIElement
    {
        /// <summary>Gets the last measurement constraint.</summary>
        public Size LastAvailableSize { get; private set; }

        /// <summary>Gets or sets the callback invoked during measurement.</summary>
        public Action? DuringMeasure { get; set; }

        /// <summary>Gets or sets the callback invoked during arrangement.</summary>
        public Action? DuringArrange { get; set; }

        /// <summary>Invokes the optional arrangement callback.</summary>
        /// <param name = "finalSize">The final layout extent.</param>
        protected override void ArrangeCore(Size finalSize) => DuringArrange?.Invoke();

        /// <summary>Measures the element using the configured size.</summary>
        /// <param name = "availableSize">The available layout space.</param>
        /// <returns>The configured desired size.</returns>
        protected override Size MeasureCore(Size availableSize)
        {
            LastAvailableSize = availableSize;
            DuringMeasure?.Invoke();
            return desiredSize;
        }
    }

    /// <summary>Provides a configurable framework element desired size.</summary>
    /// <param name = "desiredSize">The desired child size.</param>
    private sealed class FrameworkLayoutElement(Size desiredSize) : FrameworkElement
    {
        /// <summary>Returns the configured desired size.</summary>
        /// <param name = "availableSize">The available layout space.</param>
        /// <returns>The configured desired size.</returns>
        protected override Size MeasureCore(Size availableSize) => desiredSize;
    }
}
