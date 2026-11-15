// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the panels do their layout in <c>MeasureOverride</c> and <c>ArrangeOverride</c>, as in WPF, so that a derived panel can
/// take part in it and build on the layout of its base.
/// </summary>
public sealed class PanelLayoutOverrideTests
{
    /// <summary>The width of each child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The height of each child.</summary>
    private const double ChildHeight = 20;

    /// <summary>The size available to a layout pass.</summary>
    private const double Available = 200;

    /// <summary>What a derived panel adds to the size its base measured.</summary>
    private const double Extra = 7;

    /// <summary>The number of children.</summary>
    private const int ChildCount = 2;

    /// <summary>Verifies a panel derived from a stack panel is asked to measure and arrange, and its base stacks the children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StackPanelLaysOutThroughTheOverrides()
    {
        var panel = new ProbeStackPanel();
        var (measured, arranged, second) = Layout(panel, panel.Log);

        await Assert.That(measured).IsEqualTo(new(ChildWidth, ChildHeight * ChildCount));
        await Assert.That(arranged).IsEqualTo(new(Available, Available));
        await Assert.That(second).IsEqualTo(new(0, ChildHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ChildWidth + Extra, (ChildHeight * ChildCount) + Extra));
    }

    /// <summary>Verifies a panel derived from a wrap panel is asked to measure and arrange, and its base puts the children in a row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapPanelLaysOutThroughTheOverrides()
    {
        var panel = new ProbeWrapPanel();
        var (measured, arranged, second) = Layout(panel, panel.Log);

        await Assert.That(measured).IsEqualTo(new(ChildWidth * ChildCount, ChildHeight));
        await Assert.That(arranged).IsEqualTo(new(Available, Available));
        await Assert.That(second).IsEqualTo(new(ChildWidth, 0));
        await Assert.That(panel.DesiredSize).IsEqualTo(new((ChildWidth * ChildCount) + Extra, ChildHeight + Extra));
    }

    /// <summary>Verifies a panel derived from a dock panel is asked to measure and arrange, and its base docks the children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DockPanelLaysOutThroughTheOverrides()
    {
        var panel = new ProbeDockPanel();
        var (measured, arranged, second) = Layout(panel, panel.Log);

        await Assert.That(measured).IsEqualTo(new(ChildWidth * ChildCount, ChildHeight));
        await Assert.That(arranged).IsEqualTo(new(Available, Available));
        await Assert.That(second.X).IsEqualTo(ChildWidth);
        await Assert.That(panel.DesiredSize).IsEqualTo(new((ChildWidth * ChildCount) + Extra, ChildHeight + Extra));
    }

    /// <summary>Verifies a panel derived from a grid is asked to measure and arrange, and its base overlays the children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GridLaysOutThroughTheOverrides()
    {
        var panel = new ProbeGrid();
        var (measured, arranged, _) = Layout(panel, panel.Log);

        await Assert.That(measured).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(arranged).IsEqualTo(new(Available, Available));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ChildWidth + Extra, ChildHeight + Extra));
    }

    /// <summary>Verifies a panel derived from a canvas is asked to measure and arrange, and its base places the children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanvasLaysOutThroughTheOverrides()
    {
        var panel = new ProbeCanvas();
        var (measured, arranged, second) = Layout(panel, panel.Log, static child => Canvas.SetLeft(child, ChildWidth));

        await Assert.That(measured).IsEqualTo(default(Size));
        await Assert.That(arranged).IsEqualTo(new(Available, Available));
        await Assert.That(second).IsEqualTo(new(ChildWidth, 0));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(Extra, Extra));
    }

    /// <summary>Adds the children, lays the panel out and reports what its overrides saw.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="log">The record of the overrides of the panel.</param>
    /// <param name="place">Positions the second child before the layout; null to leave it.</param>
    /// <returns>The size the base measured, the size the base arranged and the position of the second child.</returns>
    private static (Size Measured, Size Arranged, Point Second) Layout(Panel panel, LayoutLog log, Action<Border>? place = null)
    {
        var second = new Border { Width = ChildWidth, Height = ChildHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        _ = panel.Children.Add(new Border { Width = ChildWidth, Height = ChildHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        _ = panel.Children.Add(second);
        place?.Invoke(second);
        panel.Measure(new(Available, Available));
        panel.Arrange(new(0, 0, Available, Available));
        return (log.Measured, log.Arranged, second.TranslatePoint(default, panel));
    }

    /// <summary>Records what the overrides of a derived panel were given by their base.</summary>
    private sealed class LayoutLog
    {
        /// <summary>Gets the size the base measured; empty until the measure override ran.</summary>
        internal Size Measured { get; private set; } = Size.Empty;

        /// <summary>Gets the size the base arranged; empty until the arrange override ran.</summary>
        internal Size Arranged { get; private set; } = Size.Empty;

        /// <summary>Records the size the base measured and returns it with the extra of the derived panel.</summary>
        /// <param name="size">The size the base measured.</param>
        /// <returns>The size the derived panel reports.</returns>
        internal Size Measure(Size size)
        {
            Measured = size;
            return new(size.Width + Extra, size.Height + Extra);
        }

        /// <summary>Records the size the base arranged and returns it.</summary>
        /// <param name="size">The size the base arranged.</param>
        /// <returns>The same size.</returns>
        internal Size Arrange(Size size)
        {
            Arranged = size;
            return size;
        }
    }

    /// <summary>A panel derived from a stack panel.</summary>
    private sealed class ProbeStackPanel : StackPanel
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal LayoutLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Log.Measure(base.MeasureOverride(availableSize));

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => Log.Arrange(base.ArrangeOverride(finalSize));
    }

    /// <summary>A panel derived from a wrap panel.</summary>
    private sealed class ProbeWrapPanel : WrapPanel
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal LayoutLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Log.Measure(base.MeasureOverride(availableSize));

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => Log.Arrange(base.ArrangeOverride(finalSize));
    }

    /// <summary>A panel derived from a dock panel.</summary>
    private sealed class ProbeDockPanel : DockPanel
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal LayoutLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Log.Measure(base.MeasureOverride(availableSize));

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => Log.Arrange(base.ArrangeOverride(finalSize));
    }

    /// <summary>A panel derived from a grid.</summary>
    private sealed class ProbeGrid : Grid
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal LayoutLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Log.Measure(base.MeasureOverride(availableSize));

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => Log.Arrange(base.ArrangeOverride(finalSize));
    }

    /// <summary>A panel derived from a canvas.</summary>
    private sealed class ProbeCanvas : Canvas
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal LayoutLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Log.Measure(base.MeasureOverride(availableSize));

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => Log.Arrange(base.ArrangeOverride(finalSize));
    }
}
