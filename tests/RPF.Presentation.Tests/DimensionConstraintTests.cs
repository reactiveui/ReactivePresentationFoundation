// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies framework element width and height constraints.</summary>
public sealed class DimensionConstraintTests
{
    /// <summary>The natural content width.</summary>
    private const double NaturalWidth = 20;

    /// <summary>The natural content height.</summary>
    private const double NaturalHeight = 30;

    /// <summary>The available layout width.</summary>
    private const double AvailableWidth = 100;

    /// <summary>The available layout height.</summary>
    private const double AvailableHeight = 100;

    /// <summary>The minimum width used by constraint cases.</summary>
    private const double MinimumWidth = 80;

    /// <summary>The minimum height used by constraint cases.</summary>
    private const double MinimumHeight = 70;

    /// <summary>The maximum width used by constraint cases.</summary>
    private const double MaximumWidth = 10;

    /// <summary>The maximum height used by constraint cases.</summary>
    private const double MaximumHeight = 15;

    /// <summary>The smaller layout width.</summary>
    private const double SmallSlotWidth = 30;

    /// <summary>The smaller layout height.</summary>
    private const double SmallSlotHeight = 40;

    /// <summary>The explicit width before applying maximum constraints.</summary>
    private const double ExplicitWidth = 90;

    /// <summary>The explicit height before applying maximum constraints.</summary>
    private const double ExplicitHeight = 60;

    /// <summary>The maximum width for explicit dimensions.</summary>
    private const double ExplicitMaximumWidth = 50;

    /// <summary>The maximum height for explicit dimensions.</summary>
    private const double ExplicitMaximumHeight = 40;

    /// <summary>The centered bounds origin for the maximum constraint case.</summary>
    private static readonly Point MaximumBoundsOrigin = new(45, 42.5);

    /// <summary>The centered bounds origin for the conflicting width constraint case.</summary>
    private static readonly Point ConflictingBoundsOrigin = new(10, 0);

    /// <summary>The centered bounds origin for the explicit size constraint case.</summary>
    private static readonly Point ExplicitBoundsOrigin = new(25, 30);

    /// <summary>Verifies dimension constraint defaults.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DefaultsUseZeroMinimumsAndUnboundedMaximums()
    {
        var element = new FrameworkElement();

        await Assert.That(element.MinWidth).IsEqualTo(0);
        await Assert.That(element.MinHeight).IsEqualTo(0);
        await Assert.That(element.MaxWidth).IsEqualTo(double.PositiveInfinity);
        await Assert.That(element.MaxHeight).IsEqualTo(double.PositiveInfinity);
    }

    /// <summary>Verifies all dimension constraints reject negative, NaN, and negative infinity values.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConstraintsRejectInvalidValues()
    {
        var element = new FrameworkElement();
        Action<double>[] setters =
        [
            value => element.MinWidth = value,
            value => element.MinHeight = value,
            value => element.MaxWidth = value,
            value => element.MaxHeight = value,
        ];
        double[] invalidValues = [-1, double.NaN, double.NegativeInfinity];

        foreach (var setter in setters)
        {
            foreach (var invalidValue in invalidValues)
            {
                await Assert.That(() => setter(invalidValue)).Throws<ArgumentException>();
            }
        }
    }

    /// <summary>Verifies positive infinity remains valid for maximum dimensions.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MaximumConstraintsAllowPositiveInfinity()
    {
        var element = new FrameworkElement
        {
            MaxWidth = double.PositiveInfinity,
            MaxHeight = double.PositiveInfinity,
        };

        await Assert.That(element.MaxWidth).IsEqualTo(double.PositiveInfinity);
        await Assert.That(element.MaxHeight).IsEqualTo(double.PositiveInfinity);
    }

    /// <summary>Verifies measurement and arrangement follow the native WPF dimension constraint probe.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MeasureAndArrangeApplyDimensionConstraints()
    {
        var minimum = new LayoutElement { MinWidth = MinimumWidth, MinHeight = MinimumHeight };
        Layout(minimum, AvailableWidth, AvailableHeight);
        await AssertLayout(minimum, AvailableWidth, AvailableHeight, MinimumWidth, MinimumHeight, AvailableWidth, AvailableHeight);

        var maximum = new LayoutElement { MaxWidth = MaximumWidth, MaxHeight = MaximumHeight };
        Layout(maximum, AvailableWidth, AvailableHeight);
        await AssertLayout(maximum, MaximumWidth, MaximumHeight, MaximumWidth, MaximumHeight, NaturalWidth, NaturalHeight);
        var maximumBounds = maximum.Bounds;
        await Assert.That(new Point(maximumBounds.X, maximumBounds.Y)).IsEqualTo(MaximumBoundsOrigin);

        var conflicting = new LayoutElement
        {
            MinWidth = MinimumWidth,
            MaxWidth = MaximumWidth,
            Width = NaturalWidth,
        };
        Layout(conflicting, AvailableWidth, AvailableHeight);
        await AssertLayout(conflicting, MinimumWidth, AvailableHeight, MinimumWidth, NaturalHeight, MinimumWidth, AvailableHeight);
        var conflictingBounds = conflicting.Bounds;
        await Assert.That(new Point(conflictingBounds.X, conflictingBounds.Y)).IsEqualTo(ConflictingBoundsOrigin);

        var smallerSlot = new LayoutElement { MinWidth = MinimumWidth, MinHeight = MinimumHeight };
        Layout(smallerSlot, SmallSlotWidth, SmallSlotHeight);
        await AssertLayout(smallerSlot, MinimumWidth, MinimumHeight, SmallSlotWidth, SmallSlotHeight, MinimumWidth, MinimumHeight);

        var explicitSize = new LayoutElement
        {
            Width = ExplicitWidth,
            Height = ExplicitHeight,
            MaxWidth = ExplicitMaximumWidth,
            MaxHeight = ExplicitMaximumHeight,
        };
        Layout(explicitSize, AvailableWidth, AvailableHeight);
        await AssertLayout(explicitSize, ExplicitMaximumWidth, ExplicitMaximumHeight, ExplicitMaximumWidth, ExplicitMaximumHeight, ExplicitMaximumWidth, ExplicitMaximumHeight);
        var explicitBounds = explicitSize.Bounds;
        await Assert.That(new Point(explicitBounds.X, explicitBounds.Y)).IsEqualTo(ExplicitBoundsOrigin);
    }

    /// <summary>Measures and arranges an element in the requested slot.</summary>
    /// <param name="element">The element under test.</param>
    /// <param name="slotWidth">The available slot width.</param>
    /// <param name="slotHeight">The available slot height.</param>
    private static void Layout(LayoutElement element, double slotWidth, double slotHeight)
    {
        element.Measure(new(slotWidth, slotHeight));
        element.Arrange(new(0, 0, slotWidth, slotHeight));
    }

    /// <summary>Verifies the observed measure constraint, desired size, arrange size, and actual size.</summary>
    /// <param name="element">The element with recorded layout values.</param>
    /// <param name="measureWidth">The expected measure width.</param>
    /// <param name="measureHeight">The expected measure height.</param>
    /// <param name="desiredWidth">The expected desired width.</param>
    /// <param name="desiredHeight">The expected desired height.</param>
    /// <param name="arrangeWidth">The expected arrange width.</param>
    /// <param name="arrangeHeight">The expected arrange height.</param>
    /// <returns>A task representing the assertions.</returns>
    private static async Task AssertLayout(
        LayoutElement element,
        double measureWidth,
        double measureHeight,
        double desiredWidth,
        double desiredHeight,
        double arrangeWidth,
        double arrangeHeight)
    {
        await Assert.That(element.MeasureConstraint).IsEqualTo(new(measureWidth, measureHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(desiredWidth, desiredHeight));
        await Assert.That(element.ArrangeSize).IsEqualTo(new(arrangeWidth, arrangeHeight));
        await Assert.That(element.ActualWidth).IsEqualTo(arrangeWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(arrangeHeight);
    }

    /// <summary>Returns natural content size and records framework element layout inputs.</summary>
    private sealed class LayoutElement : FrameworkElement
    {
        /// <summary>Gets the constraint passed to measurement.</summary>
        public Size MeasureConstraint { get; private set; }

        /// <summary>Gets the size passed to arrangement.</summary>
        public Size ArrangeSize { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureConstraint = availableSize;
            return new(NaturalWidth, NaturalHeight);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize) => ArrangeSize = finalSize;
    }
}
