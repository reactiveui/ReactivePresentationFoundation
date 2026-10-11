// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies stack panel layout and child traversal.</summary>
public sealed class StackPanelTraversalTests
{
    /// <summary>The available and arranged layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The origin coordinate.</summary>
    private const double Origin = 0;

    /// <summary>The first child width.</summary>
    private const double FirstWidth = 20;

    /// <summary>The first child height.</summary>
    private const double FirstHeight = 10;

    /// <summary>The second child width.</summary>
    private const double SecondWidth = 30;

    /// <summary>The second child height.</summary>
    private const double SecondHeight = 15;

    /// <summary>The third child width.</summary>
    private const double ThirdWidth = 12;

    /// <summary>The third child height.</summary>
    private const double ThirdHeight = 8;

    /// <summary>The desired width of a vertical stack.</summary>
    private const double VerticalDesiredWidth = SecondWidth;

    /// <summary>The desired height of a vertical stack.</summary>
    private const double VerticalDesiredHeight = FirstHeight + SecondHeight + ThirdHeight;

    /// <summary>The desired width of a horizontal stack.</summary>
    private const double HorizontalDesiredWidth = FirstWidth + SecondWidth + ThirdWidth;

    /// <summary>The desired height of a horizontal stack.</summary>
    private const double HorizontalDesiredHeight = SecondHeight;

    /// <summary>The first mutation child dimension.</summary>
    private const double MutationChildExtent = 1;

    /// <summary>Verifies vertical measurement and arrangement visit children in order.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task VerticalLayoutMeasuresAndArrangesChildrenInOrder()
    {
        var panel = new StackPanel();
        var first = new LayoutElement(new(FirstWidth, FirstHeight));
        var second = new LayoutElement(new(SecondWidth, SecondHeight));
        var third = new LayoutElement(new(ThirdWidth, ThirdHeight));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(third);

        panel.Measure(new(LayoutExtent, LayoutExtent));
        panel.Arrange(new(Origin, Origin, LayoutExtent, LayoutExtent));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(VerticalDesiredWidth, VerticalDesiredHeight));
        await Assert.That(first.LastAvailableSize).IsEqualTo(new(LayoutExtent, double.PositiveInfinity));
        await Assert.That(second.LastAvailableSize).IsEqualTo(new(LayoutExtent, double.PositiveInfinity));
        await Assert.That(third.LastAvailableSize).IsEqualTo(new(LayoutExtent, double.PositiveInfinity));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, LayoutExtent, FirstHeight));
        await Assert.That(second.Bounds).IsEqualTo(new(Origin, FirstHeight, LayoutExtent, SecondHeight));
        await Assert.That(third.Bounds).IsEqualTo(new(Origin, FirstHeight + SecondHeight, LayoutExtent, ThirdHeight));
    }

    /// <summary>Verifies horizontal measurement and arrangement visit children in order.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task HorizontalLayoutMeasuresAndArrangesChildrenInOrder()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        var first = new LayoutElement(new(FirstWidth, FirstHeight));
        var second = new LayoutElement(new(SecondWidth, SecondHeight));
        var third = new LayoutElement(new(ThirdWidth, ThirdHeight));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(third);

        panel.Measure(new(LayoutExtent, LayoutExtent));
        panel.Arrange(new(Origin, Origin, LayoutExtent, LayoutExtent));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(HorizontalDesiredWidth, HorizontalDesiredHeight));
        await Assert.That(first.LastAvailableSize).IsEqualTo(new(double.PositiveInfinity, LayoutExtent));
        await Assert.That(second.LastAvailableSize).IsEqualTo(new(double.PositiveInfinity, LayoutExtent));
        await Assert.That(third.LastAvailableSize).IsEqualTo(new(double.PositiveInfinity, LayoutExtent));
        await Assert.That(first.Bounds).IsEqualTo(new(Origin, Origin, FirstWidth, LayoutExtent));
        await Assert.That(second.Bounds).IsEqualTo(new(FirstWidth, Origin, SecondWidth, LayoutExtent));
        await Assert.That(third.Bounds).IsEqualTo(new(FirstWidth + SecondWidth, Origin, ThirdWidth, LayoutExtent));
    }

    /// <summary>Verifies a child collection mutation during measurement fails fast.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MeasureChildCollectionMutationThrows()
    {
        var panel = new StackPanel();
        var child = new LayoutElement(new(FirstWidth, FirstHeight));
        _ = panel.Children.Add(child);
        child.DuringMeasure = () => panel.Children.Add(new LayoutElement(new(MutationChildExtent, MutationChildExtent)));

        await Assert.That(() => panel.Measure(new(LayoutExtent, LayoutExtent))).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a child collection mutation during arrangement fails fast.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangeChildCollectionMutationThrows()
    {
        var panel = new StackPanel();
        var child = new LayoutElement(new(FirstWidth, FirstHeight));
        _ = panel.Children.Add(child);
        panel.Measure(new(LayoutExtent, LayoutExtent));
        child.DuringArrange = () => panel.Children.Add(new LayoutElement(new(MutationChildExtent, MutationChildExtent)));

        await Assert.That(() =>
        {
            try
            {
                panel.Arrange(new(Origin, Origin, LayoutExtent, LayoutExtent));
            }
            finally
            {
                child.DuringArrange = null;
            }
        }).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies repeating unchanged layout retains its child results and callbacks.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RepeatedLayoutKeepsBoundsAndSkipsUnchangedChildCallbacks()
    {
        var panel = new StackPanel();
        var first = new LayoutElement(new(FirstWidth, FirstHeight));
        var second = new LayoutElement(new(SecondWidth, SecondHeight));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);

        panel.Measure(new(LayoutExtent, LayoutExtent));
        panel.Arrange(new(Origin, Origin, LayoutExtent, LayoutExtent));
        var firstBounds = first.Bounds;
        var secondBounds = second.Bounds;
        panel.Measure(new(LayoutExtent, LayoutExtent));
        panel.Arrange(new(Origin, Origin, LayoutExtent, LayoutExtent));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(SecondWidth, FirstHeight + SecondHeight));
        await Assert.That(first.Bounds).IsEqualTo(firstBounds);
        await Assert.That(second.Bounds).IsEqualTo(secondBounds);
        await Assert.That(first.MeasureCount).IsEqualTo(1);
        await Assert.That(second.MeasureCount).IsEqualTo(1);
        await Assert.That(first.ArrangeCount).IsEqualTo(1);
        await Assert.That(second.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Provides a desired size and records layout callbacks.</summary>
    /// <param name="desiredSize">The configured desired size.</param>
    private sealed class LayoutElement(Size desiredSize) : UIElement
    {
        /// <summary>Gets the last available measurement size.</summary>
        public Size LastAvailableSize { get; private set; }

        /// <summary>Gets or sets the callback invoked during measurement.</summary>
        public Action? DuringMeasure { get; set; }

        /// <summary>Gets or sets the callback invoked during arrangement.</summary>
        public Action? DuringArrange { get; set; }

        /// <summary>Gets the number of measurement callbacks.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the number of arrangement callbacks.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Invokes the configured arrangement callback.</summary>
        /// <param name="finalSize">The final layout size.</param>
        protected override void ArrangeCore(Size finalSize)
        {
            ArrangeCount++;
            DuringArrange?.Invoke();
        }

        /// <summary>Measures using the configured desired size.</summary>
        /// <param name="availableSize">The available measurement size.</param>
        /// <returns>The configured desired size.</returns>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureCount++;
            LastAvailableSize = availableSize;
            DuringMeasure?.Invoke();
            return desiredSize;
        }
    }
}
