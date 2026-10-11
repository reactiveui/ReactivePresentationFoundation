// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies native Canvas measurement and positioning behavior.</summary>
public sealed class CanvasLayoutTests
{
    /// <summary>The arranged canvas width.</summary>
    private const double CanvasWidth = 100;

    /// <summary>The arranged canvas height.</summary>
    private const double CanvasHeight = 80;

    /// <summary>The child width.</summary>
    private const double ChildWidth = 20;

    /// <summary>The child height.</summary>
    private const double ChildHeight = 10;

    /// <summary>The zero desired extent of a Canvas.</summary>
    private const double ZeroExtent = 0;

    /// <summary>The left coordinate used by the precedence case.</summary>
    private const double PrecedenceLeft = 5;

    /// <summary>The top coordinate used by the precedence case.</summary>
    private const double PrecedenceTop = 6;

    /// <summary>The right offset used by the positioning cases.</summary>
    private const double EdgeRightOffset = 7;

    /// <summary>The bottom offset used by the positioning cases.</summary>
    private const double EdgeBottomOffset = 8;

    /// <summary>A valid negative offset.</summary>
    private const double NegativeOffset = -5;

    /// <summary>A valid positive offset.</summary>
    private const double ValidOffset = 1;

    /// <summary>The left coordinate applied during the relayout case.</summary>
    private const double RelayoutLeft = 12;

    /// <summary>The index of the initial observed attached-property value.</summary>
    private const int InitialObservedValueIndex = 0;

    /// <summary>The index of the changed observed attached-property value.</summary>
    private const int ChangedObservedValueIndex = 1;

    /// <summary>The index of the restored default attached-property value.</summary>
    private const int RestoredObservedValueIndex = 2;

    /// <summary>The expected number of distinct offset notifications.</summary>
    private const int DistinctOffsetNotificationCount = 3;

    /// <summary>Verifies Canvas measures children without contributing to its desired size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasureUsesInfiniteConstraintsAndReturnsZeroDesiredSize()
    {
        var canvas = new Canvas();
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        _ = canvas.Children.Add(child);

        canvas.Measure(new(CanvasWidth, CanvasHeight));

        await Assert.That(child.LastAvailableSize).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(canvas.DesiredSize).IsEqualTo(new(ZeroExtent, ZeroExtent));
    }

    /// <summary>Verifies Left and Top coordinates take precedence during arrangement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrangeUsesLeftAndTopCoordinates()
    {
        var canvas = new Canvas();
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        Canvas.SetLeft(child, PrecedenceLeft);
        Canvas.SetTop(child, PrecedenceTop);
        Canvas.SetRight(child, EdgeRightOffset);
        Canvas.SetBottom(child, EdgeBottomOffset);
        _ = canvas.Children.Add(child);
        canvas.Measure(new(CanvasWidth, CanvasHeight));

        canvas.Arrange(new(0, 0, CanvasWidth, CanvasHeight));

        await Assert.That(child.Bounds).IsEqualTo(new(PrecedenceLeft, PrecedenceTop, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies Right and Bottom coordinates position children from the far edges.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrangeUsesRightAndBottomWhenLeftAndTopAreUnset()
    {
        var canvas = new Canvas();
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        Canvas.SetRight(child, EdgeRightOffset);
        Canvas.SetBottom(child, EdgeBottomOffset);
        _ = canvas.Children.Add(child);
        canvas.Measure(new(CanvasWidth, CanvasHeight));

        canvas.Arrange(new(0, 0, CanvasWidth, CanvasHeight));

        await Assert.That(child.Bounds).IsEqualTo(new(CanvasWidth - ChildWidth - EdgeRightOffset, CanvasHeight - ChildHeight - EdgeBottomOffset, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies offset changes invalidate arrangement and are applied on the next pass.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetChangeInvalidatesArrangement()
    {
        var canvas = new Canvas();
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        _ = canvas.Children.Add(child);
        canvas.Measure(new(CanvasWidth, CanvasHeight));
        canvas.Arrange(new(0, 0, CanvasWidth, CanvasHeight));

        Canvas.SetLeft(child, RelayoutLeft);
        await Assert.That(canvas.IsArrangeValid).IsFalse();
        await Assert.That(canvas.IsMeasureValid).IsTrue();
        await Assert.That(child.IsMeasureValid).IsTrue();
        canvas.Arrange(new(0, 0, CanvasWidth, CanvasHeight));

        await Assert.That(child.Bounds.X).IsEqualTo(RelayoutLeft);
    }

    /// <summary>Verifies finite negative offsets and NaN are accepted while infinity is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetsValidateFiniteValuesAndAllowNaN()
    {
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        Canvas.SetLeft(child, NegativeOffset);
        Canvas.SetTop(child, double.NaN);

        await Assert.That(Canvas.GetLeft(child)).IsEqualTo(NegativeOffset);
        await Assert.That(double.IsNaN(Canvas.GetTop(child))).IsTrue();
        await Assert.That(() => Canvas.SetLeft(child, double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => Canvas.SetBottom(child, double.NegativeInfinity)).Throws<ArgumentException>();
    }

    /// <summary>Verifies attached offset accessors reject null elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetAccessorsRejectNullElements()
    {
        await Assert.That(static () => Canvas.SetLeft(null!, ValidOffset)).Throws<ArgumentNullException>();
        await Assert.That(static () => Canvas.GetTop(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies offset observation publishes defaults, changes, and clearing without duplicates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetObservationPublishesDistinctChangesAndClear()
    {
        var child = new LayoutElement(new(ChildWidth, ChildHeight));
        var values = new List<object?>();
        using var subscription = child.ObserveValue(Canvas.LeftProperty).Subscribe(new Observer<object?>(values.Add));

        Canvas.SetLeft(child, RelayoutLeft);
        Canvas.SetLeft(child, RelayoutLeft);
        child.ClearValue(Canvas.LeftProperty);

        await Assert.That(values.Count).IsEqualTo(DistinctOffsetNotificationCount);
        await Assert.That(double.IsNaN((double)values[InitialObservedValueIndex]!)).IsTrue();
        await Assert.That(values[ChangedObservedValueIndex]).IsEqualTo(RelayoutLeft);
        await Assert.That(double.IsNaN((double)values[RestoredObservedValueIndex]!)).IsTrue();
    }

    /// <summary>Publishes clipping through the reactive dependency-property hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClippingPublishesDistinctReactiveValuesAndRestoresDefault()
    {
        const int ExpectedNotifications = 3;
        var canvas = new Canvas();
        var values = new List<object?>();
        using var subscription = canvas.ObserveValue(UIElement.ClipToBoundsProperty).Subscribe(new Observer<object?>(values.Add));
        canvas.ClipToBounds = true;
        canvas.ClipToBounds = true;
        canvas.ClearValue(UIElement.ClipToBoundsProperty);
        var restored = canvas.ClipToBounds;

        await Assert.That(values.Count).IsEqualTo(ExpectedNotifications);
        await Assert.That((bool)values[0]!).IsFalse();
        await Assert.That((bool)values[1]!).IsTrue();
        await Assert.That((bool)values[2]!).IsFalse();
        await Assert.That(restored).IsFalse();
    }

    /// <summary>Provides a deterministic desired size and records its measure constraint.</summary>
    /// <param name="desiredSize">The configured desired size.</param>
    private sealed class LayoutElement(Size desiredSize) : FrameworkElement
    {
        /// <summary>Gets the last measurement constraint.</summary>
        public Size LastAvailableSize { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            LastAvailableSize = availableSize;
            return desiredSize;
        }
    }
}
