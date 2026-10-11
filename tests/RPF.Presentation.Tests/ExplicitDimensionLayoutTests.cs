// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies explicit framework element dimensions during layout.</summary>
public sealed class ExplicitDimensionLayoutTests
{
    /// <summary>The explicit element width.</summary>
    private const double ExplicitWidth = 90;

    /// <summary>The explicit element height.</summary>
    private const double ExplicitHeight = 60;

    /// <summary>The natural content width.</summary>
    private const double NaturalWidth = 20;

    /// <summary>The natural content height.</summary>
    private const double NaturalHeight = 30;

    /// <summary>The regular layout slot width.</summary>
    private const double SlotWidth = 100;

    /// <summary>The regular layout slot height.</summary>
    private const double SlotHeight = 100;

    /// <summary>The smaller layout slot width.</summary>
    private const double SmallSlotWidth = 30;

    /// <summary>The smaller layout slot height.</summary>
    private const double SmallSlotHeight = 40;

    /// <summary>The overflowing natural content width.</summary>
    private const double OverflowWidth = 200;

    /// <summary>The overflowing natural content height.</summary>
    private const double OverflowHeight = 120;

    /// <summary>An invalid negative dimension.</summary>
    private const double InvalidDimension = -1;

    /// <summary>The retained natural width for the centered arrange case.</summary>
    private const double CenteredNaturalWidth = 80;

    /// <summary>The retained natural height for the centered arrange case.</summary>
    private const double CenteredNaturalHeight = 70;

    /// <summary>The horizontal offset for the centered arrange case.</summary>
    private const double CenteredOffsetX = 10;

    /// <summary>The vertical offset for the centered arrange case.</summary>
    private const double CenteredOffsetY = 15;

    /// <summary>Verifies explicit dimensions constrain measurement even when the slot is smaller or unbounded.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitWidthAndHeightBoundTheMeasureOverrideConstraint()
    {
        var regularSlot = new LayoutElement { Width = ExplicitWidth, Height = ExplicitHeight };
        regularSlot.Measure(new(SlotWidth, SlotHeight));
        await Assert.That(regularSlot.MeasureConstraint).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(regularSlot.DesiredSize).IsEqualTo(new(ExplicitWidth, ExplicitHeight));

        var smallSlot = new LayoutElement { Width = ExplicitWidth, Height = ExplicitHeight };
        smallSlot.Measure(new(SmallSlotWidth, SmallSlotHeight));
        await Assert.That(smallSlot.MeasureConstraint).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(smallSlot.DesiredSize).IsEqualTo(new(SmallSlotWidth, SmallSlotHeight));

        var unboundedSlot = new LayoutElement { Width = ExplicitWidth, Height = ExplicitHeight };
        unboundedSlot.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(unboundedSlot.MeasureConstraint).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(unboundedSlot.DesiredSize).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
    }

    /// <summary>Verifies explicit dimensions retain their requested geometry in a smaller arrange slot.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitWidthAndHeightKeepTheirActualSizeWhenSlotIsSmaller()
    {
        var element = new LayoutElement { Width = ExplicitWidth, Height = ExplicitHeight };
        element.Measure(new(SmallSlotWidth, SmallSlotHeight));
        element.Arrange(new(0, 0, SmallSlotWidth, SmallSlotHeight));

        await Assert.That(element.DesiredSize).IsEqualTo(new(SmallSlotWidth, SmallSlotHeight));
        await Assert.That(element.ActualWidth).IsEqualTo(ExplicitWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(ExplicitHeight);
    }

    /// <summary>Verifies an explicit width bounds its measure constraint while height remains automatic.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitWidthConstrainsOnlyTheWidth()
    {
        var element = new LayoutElement { Width = ExplicitWidth };
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));

        await Assert.That(element.MeasureConstraint).IsEqualTo(new(ExplicitWidth, SlotHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(ExplicitWidth, NaturalHeight));
        await Assert.That(element.ActualWidth).IsEqualTo(ExplicitWidth);
    }

    /// <summary>Verifies an explicit height bounds its measure constraint while width remains automatic.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitHeightConstrainsOnlyTheHeight()
    {
        var element = new LayoutElement { Height = ExplicitHeight };
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));

        await Assert.That(element.MeasureConstraint).IsEqualTo(new(SlotWidth, ExplicitHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(NaturalWidth, ExplicitHeight));
        await Assert.That(element.ActualHeight).IsEqualTo(ExplicitHeight);
    }

    /// <summary>Verifies automatic dimensions clamp desired size while retaining natural render size.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticDimensionsRetainOverflowingNaturalSize()
    {
        var regularSlot = new LayoutElement(OverflowWidth, OverflowHeight);
        regularSlot.Measure(new(SlotWidth, SlotHeight));
        regularSlot.Arrange(new(0, 0, SlotWidth, SlotHeight));
        await Assert.That(regularSlot.DesiredSize).IsEqualTo(new(SlotWidth, SlotHeight));
        await Assert.That(regularSlot.ActualWidth).IsEqualTo(OverflowWidth);
        await Assert.That(regularSlot.ActualHeight).IsEqualTo(OverflowHeight);

        var smallSlot = new LayoutElement(OverflowWidth, OverflowHeight);
        smallSlot.Measure(new(SmallSlotWidth, SmallSlotHeight));
        smallSlot.Arrange(new(0, 0, SmallSlotWidth, SmallSlotHeight));
        await Assert.That(smallSlot.DesiredSize).IsEqualTo(new(SmallSlotWidth, SmallSlotHeight));
        await Assert.That(smallSlot.ActualWidth).IsEqualTo(OverflowWidth);
        await Assert.That(smallSlot.ActualHeight).IsEqualTo(OverflowHeight);
    }

    /// <summary>Verifies natural content may overflow explicit dimensions during arrangement.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitDimensionsRetainOverflowingNaturalRenderSize()
    {
        var element = new LayoutElement(OverflowWidth, OverflowHeight) { Width = ExplicitWidth, Height = ExplicitHeight };
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));

        await Assert.That(element.MeasureConstraint).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(element.ActualWidth).IsEqualTo(OverflowWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(OverflowHeight);
    }

    /// <summary>Verifies explicit dimensions reject invalid values while allowing NaN as automatic size.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitDimensionsValidateValuesAndAllowNaN()
    {
        var element = new LayoutElement();
        await Assert.That(() => element.Width = InvalidDimension).Throws<ArgumentException>();
        await Assert.That(() => element.Height = InvalidDimension).Throws<ArgumentException>();
        await Assert.That(() => element.Width = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => element.Height = double.PositiveInfinity).Throws<ArgumentException>();

        element.Width = double.NaN;
        element.Height = double.NaN;
        await Assert.That(double.IsNaN(element.Width)).IsTrue();
        await Assert.That(double.IsNaN(element.Height)).IsTrue();
    }

    /// <summary>Verifies arrangement retains natural size after a smaller measure slot.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SmallerMeasureSlotRetainsNaturalSizeInCenteredLargerArrangeSlot()
    {
        var element = new LayoutElement(CenteredNaturalWidth, CenteredNaturalHeight)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        element.Measure(new(SmallSlotWidth, SmallSlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));

        await Assert.That(element.DesiredSize).IsEqualTo(new(SmallSlotWidth, SmallSlotHeight));
        await Assert.That(element.ActualWidth).IsEqualTo(CenteredNaturalWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(CenteredNaturalHeight);
        await Assert.That(new Point(element.Bounds.X, element.Bounds.Y)).IsEqualTo(new(CenteredOffsetX, CenteredOffsetY));
    }

    /// <summary>Verifies changing and clearing explicit dimensions invalidates cached measurement.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAndClearingExplicitDimensionsRecalculatesMeasurement()
    {
        var element = new LayoutElement();
        element.Measure(new(SlotWidth, SlotHeight));
        await Assert.That(element.MeasureConstraint).IsEqualTo(new(SlotWidth, SlotHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(NaturalWidth, NaturalHeight));

        element.Width = ExplicitWidth;
        element.Height = ExplicitHeight;
        element.Measure(new(SlotWidth, SlotHeight));
        await Assert.That(element.MeasureConstraint).IsEqualTo(new(ExplicitWidth, ExplicitHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(ExplicitWidth, ExplicitHeight));

        element.ClearValue(FrameworkElement.WidthProperty);
        element.ClearValue(FrameworkElement.HeightProperty);
        element.Measure(new(SlotWidth, SlotHeight));
        await Assert.That(element.MeasureConstraint).IsEqualTo(new(SlotWidth, SlotHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(NaturalWidth, NaturalHeight));
    }

    /// <summary>Records the constraint passed to measurement and returns fixed natural content dimensions.</summary>
    /// <param name="naturalWidth">The width reported by measurement.</param>
    /// <param name="naturalHeight">The height reported by measurement.</param>
    private sealed class LayoutElement(double naturalWidth = NaturalWidth, double naturalHeight = NaturalHeight) : FrameworkElement
    {
        /// <summary>The natural content width.</summary>
        private readonly double _naturalWidth = naturalWidth;

        /// <summary>The natural content height.</summary>
        private readonly double _naturalHeight = naturalHeight;

        /// <summary>Gets the size constraint passed to measurement.</summary>
        public Size MeasureConstraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureConstraint = availableSize;
            return new(_naturalWidth, _naturalHeight);
        }
    }
}
