// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies grid child traversal during layout.</summary>
public sealed class GridEnumerationTests
{
    /// <summary>The available layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The first child width.</summary>
    private const double FirstWidth = 20;

    /// <summary>The first child height.</summary>
    private const double FirstHeight = 10;

    /// <summary>The second child width.</summary>
    private const double SecondWidth = 30;

    /// <summary>The second child height.</summary>
    private const double SecondHeight = 15;

    /// <summary>Verifies measure and arrange visit every child and calculate the grid size.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task LayoutVisitsEveryChild()
    {
        var grid = new Grid();
        var first = new LayoutElement(new(FirstWidth, FirstHeight));
        var second = new LayoutElement(new(SecondWidth, SecondHeight));
        _ = grid.Children.Add(first);
        _ = grid.Children.Add(second);

        grid.Measure(new(LayoutExtent, LayoutExtent));
        grid.Arrange(new(0, 0, LayoutExtent, LayoutExtent));

        await Assert.That(grid.DesiredSize).IsEqualTo(new(SecondWidth, SecondHeight));
        await Assert.That(first.MeasureCount).IsEqualTo(1);
        await Assert.That(second.MeasureCount).IsEqualTo(1);
        await Assert.That(first.ArrangeCount).IsEqualTo(1);
        await Assert.That(second.ArrangeCount).IsEqualTo(1);
        await Assert.That(first.Bounds).IsEqualTo(new(0, 0, LayoutExtent, LayoutExtent));
        await Assert.That(second.Bounds).IsEqualTo(new(0, 0, LayoutExtent, LayoutExtent));
    }

    /// <summary>Verifies adding a child during measurement does not disturb the pass: the grid visits its children by index, as Grid.cs MeasureOverride does.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MeasureChildCollectionMutationDoesNotThrow()
    {
        var grid = new Grid();
        var child = new LayoutElement(new(FirstWidth, FirstHeight));
        _ = grid.Children.Add(child);
        child.DuringMeasure = () => grid.Children.Add(new LayoutElement(new(1, 1)));

        await Assert.That(() => grid.Measure(new(LayoutExtent, LayoutExtent))).ThrowsNothing();
        await Assert.That(child.MeasureCount).IsEqualTo(1);
    }

    /// <summary>Verifies adding a child during arrangement does not disturb the pass: the grid visits its children by index, as Grid.cs ArrangeOverride does.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangeChildCollectionMutationDoesNotThrow()
    {
        var grid = new Grid();
        var child = new LayoutElement(new(FirstWidth, FirstHeight));
        _ = grid.Children.Add(child);
        grid.Measure(new(LayoutExtent, LayoutExtent));
        child.DuringArrange = () => grid.Children.Add(new LayoutElement(new(1, 1)));

        await Assert.That(() =>
        {
            try
            {
                grid.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            }
            finally
            {
                child.DuringArrange = null;
            }
        }).ThrowsNothing();
        await Assert.That(child.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Provides configurable layout callbacks and desired size.</summary>
    /// <param name="desiredSize">The child desired size.</param>
    private sealed class LayoutElement(Size desiredSize) : UIElement
    {
        /// <summary>Gets or sets a callback invoked while measuring.</summary>
        public Action? DuringMeasure { get; set; }

        /// <summary>Gets or sets a callback invoked while arranging.</summary>
        public Action? DuringArrange { get; set; }

        /// <summary>Gets the number of measure callbacks.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the number of arrange callbacks.</summary>
        public int ArrangeCount { get; private set; }

        protected override Size MeasureCore(Size availableSize)
        {
            MeasureCount++;
            DuringMeasure?.Invoke();
            return desiredSize;
        }

        protected override void ArrangeCore(Size finalSize)
        {
            ArrangeCount++;
            DuringArrange?.Invoke();
        }
    }
}
